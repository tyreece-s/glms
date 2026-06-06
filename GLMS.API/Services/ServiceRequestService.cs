using GLMS.API.DTOs;
using GLMS.API.Models;
using GLMS.API.Enums;
using GLMS.API.Patterns.State;
using GLMS.API.Patterns.Strategy;
using GLMS.API.Patterns.Validation;
using GLMS.API.Repositories;

namespace GLMS.API.Services;

/*
ServiceRequest Service:
-> The orchestratration point where every pattern in the system meets.
-> Receives IEnumerable<IValidationHandler> and IEnumerable<ICurrencyConversionStrategy> via DI.
   Program.cs is the only file that knows which handlers and strategies exist — nothing is named here (gewarren, 2026a)
-> CoR chain built dynamically from the handler list in BuildChain() — chain order matches DI registration order (Djokic, 2024).
-> Strategy resolved at runtime via dictionary keyed on CurrencyCode — O(1) lookup, no switch statement (Refactoring Guru, 2014a).
   Adding a new currency = one new strategy class + one DI line, nothing here changes (Refactoring Guru, n.d.).
-> ContractStatusHandler calls IContractState.CanCreateServiceRequest() — CoR delegates
   the status decision to the State Pattern (Khan, 2023)
-> Exchange rate fetched via IExchangeRateProvider — CachedExchangeRateProvider handles caching and stale
   fallback transparently before this service sees the result (Barbieri, 2024)
*/

public class ServiceRequestService(
    IServiceRequestRepository serviceRequestRepo,
    IContractRepository contractRepo,
    IExchangeRateProvider rateProvider,
    IEnumerable<ICurrencyConversionStrategy> strategies,
    IEnumerable<IValidationHandler> handlers,
    ILogger<ServiceRequestService> logger,
    IFileStorageService fileStorage) : IServiceRequestService
{
    private readonly IServiceRequestRepository _serviceRequestRepo = serviceRequestRepo;
    private readonly IContractRepository _contractRepo = contractRepo;
    private readonly IExchangeRateProvider _rateProvider = rateProvider;
    private readonly ILogger<ServiceRequestService> _logger = logger; // for logging exchange rate fetches and errors (gewarren, 2026b)
    private readonly IFileStorageService _fileStorage = fileStorage;

    // Create a dictionary of strategies for O(1) lookup by currency code
    private readonly Dictionary<string, ICurrencyConversionStrategy> _strategies =
        strategies.ToDictionary(s => s.CurrencyCode);

    // Handlers stored as list —> chain built per CreateAsync call via BuildChain()
    private readonly List<IValidationHandler> _handlers = [.. handlers];

    // Get all Service Requests
    public Task<List<ServiceRequest>> GetAllAsync()
    => _serviceRequestRepo.GetAllAsync();

    // Return all service requests linked to a specific contract
    public Task<List<ServiceRequest>> GetByContractIdAsync(int contractId)
        => _serviceRequestRepo.GetByContractIdAsync(contractId);

    // Returns all service requests whose parent contract belongs to a specific client -> Client-role scoping
    public Task<List<ServiceRequest>> GetByClientIdAsync(int clientId)
        => _serviceRequestRepo.GetByClientIdAsync(clientId);

    // Get a single Service Request by Pk
    public Task<ServiceRequest?> GetByIdAsync(int id)
        => _serviceRequestRepo.GetByIdAsync(id);

    // Creates a new service request from the provided DTO
    public async Task<ValidationResult> CreateAsync(ServiceRequestDto dto)
    {
        // 1 -> Load contract
        var contract = await _contractRepo.GetByIdAsync(dto.ContractId);

        // 2 -> Restore State via static factory
        contract?.State = ContractStateFactory.Create(contract.Status);

        // 3 -> Build a ValidationContext
        var context = new ValidationContext
        {
            Request = dto,
            Contract = contract
        };

        // 4 -> Build and run CoR chain
        var head = BuildChain();
        var validationResult = head.Handle(context);

        // 5 -> If validation fails, return with error message
        if (!validationResult.IsValid)
            return validationResult;

        // 6 -> Select strategy based on currency code in DTO
        if (!_strategies.TryGetValue(dto.Currency.ToUpper(), out var strategy))
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Unsupported currency: {dto.Currency}. Supported: {string.Join(", ", _strategies.Keys)}."
            };

        // 7 -> Fetch live rate
        // -> This catch only happens if both the API and cache are unavailable
        decimal rate;
        try
        {
            rate = await _rateProvider.GetRateAsync(dto.Currency.ToUpper(), "ZAR");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exchange rate provider failed for {Currency}", dto.Currency);
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "Currency conversion is temporarily unavailable. Please try again shortly."
            };
        }

        // 8 -> Convert to ZAR using strategy
        var costZar = strategy.Convert(dto.CostAmount, rate);

        // Optional file handling 
        // —> if a file was uploaded, saves it and stores the filenames
        // if not, leaves null
        string? storedFileName = null;
        string? originalFileName = null;

        // try save it if provided
        if (dto.AttachedFile is not null)
        {
            try
            {
                var fileResult = await _fileStorage.SaveAsync(dto.AttachedFile);
                storedFileName = fileResult.StoredFileName;
                originalFileName = fileResult.OriginalFileName;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                return ValidationResult.Failure(ex.Message);
            }
        }

        // 9 ->  Build entity and save
        var serviceRequest = new ServiceRequest
        {
            ContractId = dto.ContractId,
            Description = dto.Description,
            CostOriginal = dto.CostAmount,
            OriginalCurrency = dto.Currency.ToUpper(),
            CostZar = costZar,
            ExchangeRate = rate,
            Status = ServiceRequestStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            StoredFileName = storedFileName,
            OriginalFileName = originalFileName
        };

        await _serviceRequestRepo.AddAsync(serviceRequest); // save to DB

        _logger.LogInformation(
            "ServiceRequest created for Contract {ContractId}: {Amount} {Currency} = {Zar} ZAR",
            dto.ContractId, dto.CostAmount, dto.Currency, costZar); // log for debugging

        // 10 -> Return success
        return new ValidationResult { IsValid = true };
    }

    // Updates an existing service request with new values and an optional new file upload if one was not uploaded
    public async Task<ValidationResult> UpdateAsync(int id, string description, ServiceRequestStatus status, IFormFile? newFile)
    {
        var existing = await _serviceRequestRepo.GetByIdAsync(id);
        if (existing is null)
            return ValidationResult.Failure("Service request not found.");

        existing.Description = description;
        existing.Status = status;

        if (newFile is not null && string.IsNullOrEmpty(existing.StoredFileName))
        {
            try
            {
                var fileResult = await _fileStorage.SaveAsync(newFile);
                existing.StoredFileName = fileResult.StoredFileName;
                existing.OriginalFileName = fileResult.OriginalFileName;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                return ValidationResult.Failure(ex.Message);
            }
        }

        await _serviceRequestRepo.UpdateAsync(existing);
        return ValidationResult.Success();
    }

    // Deletes a service request only when its Status is Pending. Cascades to the attached file on disk.
    public async Task<ValidationResult> DeleteAsync(int id)
    {
        var serviceRequest = await _serviceRequestRepo.GetByIdAsync(id);
        if (serviceRequest is null)
            return ValidationResult.Failure("Service request not found.");

        if (serviceRequest.Status != ServiceRequestStatus.Pending)
            return ValidationResult.Failure(
                $"Cannot delete service request — status is {serviceRequest.Status}. Only Pending requests can be deleted.");

        if (serviceRequest.StoredFileName is not null)
            _fileStorage.Delete(serviceRequest.StoredFileName);

        await _serviceRequestRepo.DeleteAsync(id);
        return ValidationResult.Success();
    }

    // Builds the CoR chain dynamically from registered handlers
    // -> Links each handler to the next via SetNext()
    // -> Returns the head i.e. first handler in the list
    // -> Order determined by DI registration order in Program.cs (Djokic, 2024)
    private IValidationHandler BuildChain()
    {
        for (int i = 0; i < _handlers.Count - 1; i++)
            _handlers[i].SetNext(_handlers[i + 1]);

        return _handlers[0];
    }
}