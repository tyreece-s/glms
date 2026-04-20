using GLMS.Web.DTOs;
using GLMS.Web.Models;
using GLMS.Web.Models.Enums;
using GLMS.Web.Patterns.State;
using GLMS.Web.Patterns.Strategy;
using GLMS.Web.Patterns.Validation;
using GLMS.Web.Repositories;

namespace GLMS.Web.Services;

// ServiceRequestService.cs
// The orchestrator — connects every pattern in the system
// -> Owns the CoR validation chain — built dynamically from IEnumerable<IValidationHandler>
//    — chain order defined by DI registration order in Program.cs
//    — adding a new handler = new class + one DI line, nothing here changes
// -> Resolves currency strategy at runtime via dictionary keyed by CurrencyCode
//    — adding a new currency = new strategy class + one DI registration, nothing here changes
// -> Fetches live exchange rate via IExchangeRateProvider
// -> Converts cost to ZAR using selected strategy
// -> Persists ServiceRequest only after all validation passes
// -> ContractStateFactory called as static method — no injection needed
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
    private readonly ILogger<ServiceRequestService> _logger = logger;
    private readonly IFileStorageService _fileStorage = fileStorage;

    // Dictionary keyed by CurrencyCode — resolved once at construction time
    // -> "USD" -> UsdToZarStrategy, "EUR" -> EurToZarStrategy
    // -> Adding GBP later = new class + one DI line, dictionary auto-picks it up
    private readonly Dictionary<string, ICurrencyConversionStrategy> _strategies =
        strategies.ToDictionary(s => s.CurrencyCode);

    // Handlers stored as list — chain built per CreateAsync call via BuildChain()
    // -> Order matches DI registration order in Program.cs
    // -> ContractStatusHandler -> FileTypeHandler -> CostValidationHandler
    private readonly List<IValidationHandler> _handlers = [.. handlers];

    public Task<List<ServiceRequest>> GetAllAsync()
    => _serviceRequestRepo.GetAllAsync();

    public Task<List<ServiceRequest>> GetByContractIdAsync(int contractId)
        => _serviceRequestRepo.GetByContractIdAsync(contractId);

    public Task<ServiceRequest?> GetByIdAsync(int id)
        => _serviceRequestRepo.GetByIdAsync(id);

    public async Task<ValidationResult> CreateAsync(ServiceRequestDto dto)
    {
        // Step 1: Load contract
        var contract = await _contractRepo.GetByIdAsync(dto.ContractId);

        // Step 2: Hydrate State via static factory call — [NotMapped] so EF never sets it
        if (contract != null)
            contract.State = ContractStateFactory.Create(contract.Status);

        // Step 3: Build ValidationContext
        var context = new ValidationContext
        {
            Request = dto,
            Contract = contract
        };

        // Step 4: Build and run CoR chain
        // -> ContractStatusHandler calls contract.State.CanCreateServiceRequest()
        //    — cross-pattern wiring: CoR -> State
        var head = BuildChain();
        var validationResult = head.Handle(context);

        // Step 5: Short-circuit if any handler rejected
        if (!validationResult.IsValid)
            return validationResult;

        // Step 6: Resolve strategy from dictionary — O(1) lookup by currency code
        // -> No switch statement, no hardcoded cases
        // -> Unknown currency returns a clean validation error, not an exception
        if (!_strategies.TryGetValue(dto.Currency.ToUpper(), out var strategy))
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Unsupported currency: {dto.Currency}. Supported: {string.Join(", ", _strategies.Keys)}."
            };

        // Step 7: Fetch live rate
        // -> CachedExchangeRateProvider handles retries and stale fallback internally
        // -> This catch only fires if both the API and cache are unavailable (e.g. cold start + outage)
        // -> Translates infrastructure failure into a clean ValidationResult for the controller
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

        // Step 8: Convert to ZAR using selected strategy
        var costZar = strategy.Convert(dto.CostAmount, rate);

        // Save file to disk if one was attached and passed CoR validation
        string? storedFileName = null;
        string? originalFileName = null;

        if (dto.AttachedFile is not null)
        {
            var fileResult = await _fileStorage.SaveAsync(dto.AttachedFile);
            storedFileName = fileResult.StoredFileName;
            originalFileName = fileResult.OriginalFileName;
        }

        // Step 9: Build entity and persist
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

        await _serviceRequestRepo.AddAsync(serviceRequest);

        _logger.LogInformation(
            "ServiceRequest created for Contract {ContractId}: {Amount} {Currency} = {Zar} ZAR",
            dto.ContractId, dto.CostAmount, dto.Currency, costZar);

        // Step 10: Return success
        return new ValidationResult { IsValid = true };
    }

    public async Task UpdateAsync(ServiceRequest serviceRequest, IFormFile? newFile)
    {
        if (newFile is not null)
        {
            // Delete old file from disk if one exists
            if (serviceRequest.StoredFileName is not null)
                _fileStorage.Delete(serviceRequest.StoredFileName);

            var fileResult = await _fileStorage.SaveAsync(newFile);
            serviceRequest.StoredFileName = fileResult.StoredFileName;
            serviceRequest.OriginalFileName = fileResult.OriginalFileName;
        }

        await _serviceRequestRepo.UpdateAsync(serviceRequest);
    }

    public async Task DeleteAsync(int id)
    {
        var serviceRequest = await _serviceRequestRepo.GetByIdAsync(id);

        if (serviceRequest?.StoredFileName is not null)
            _fileStorage.Delete(serviceRequest.StoredFileName);

        await _serviceRequestRepo.DeleteAsync(id);
    }

    // Builds the CoR chain dynamically from registered handlers
    // -> Links each handler to the next via SetNext()
    // -> Returns the head — first handler in the list
    // -> Order determined by DI registration order in Program.cs
    private IValidationHandler BuildChain()
    {
        for (int i = 0; i < _handlers.Count - 1; i++)
            _handlers[i].SetNext(_handlers[i + 1]);

        return _handlers[0];
    }
}