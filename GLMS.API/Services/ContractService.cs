using GLMS.API.Models;
using GLMS.API.Enums;
using GLMS.API.DTOs;
using GLMS.API.Patterns.State;
using GLMS.API.Repositories;

namespace GLMS.API.Services;

/*
Concrete implementation of IContractService:
-> Every Contract returned has State populated via ContractStateFactory,
   restoring runtime behaviour lost when the entity was saved to the database (Emre Berk Göğer, 2025)
-> Uses FileService to handle PDF attachments, ensuring separation of concerns (Rahman, 2023)
-> Validations passed to Controller for business rules via ValidationResult (StephenWalther, 2022)
*/

public class ContractService(IContractRepository repo, IFileStorageService fileStorage) : IContractService
{
    private readonly IContractRepository _repo = repo;
    private readonly IFileStorageService _fileStorage = fileStorage;

    // Returns all contracts
    public async Task<List<Contract>> GetAllAsync()
    {
        var contracts = await _repo.GetAllAsync();

        // Restore State via Factory for each contract before returning
        foreach (var c in contracts)
            c.State = ContractStateFactory.Create(c.Status);

        return contracts;
    }

    // Returns a single contract by Pk
    public async Task<Contract?> GetByIdAsync(int id)
    {
        var contract = await _repo.GetByIdAsync(id);
        if (contract != null)
            contract.State = ContractStateFactory.Create(contract.Status);

        return contract;
    }

    // Returns a single contract by Pk with its related Client
    public async Task<Contract?> GetByIdWithClientAsync(int id)
    {
        var contract = await _repo.GetByIdWithClientAsync(id);
        if (contract != null)
            contract.State = ContractStateFactory.Create(contract.Status);

        return contract;
    }

    // Adds a new contract and optionally saves an attached PDF file
    public async Task<ValidationResult> AddAsync(Contract contract, IFormFile? file = null)
    {
        var dateValidation = EnsureValidDateRange(contract.StartDate, contract.EndDate); // check date range
        if (!dateValidation.IsValid)
            return dateValidation;

        if (file != null)
        {
            try
            {
                // Save PDF to disk, store UUID name + original name on the contract
                var result = await _fileStorage.SaveAsync(file);
                contract.StoredFileName = result.StoredFileName;
                contract.OriginalFileName = result.OriginalFileName;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                return ValidationResult.Failure(ex.Message); // return file validation errors to controller
            }
        }

        await _repo.AddAsync(contract);
        return ValidationResult.Success();
    }

    // Updates an existing contract and optionally replaces its attached PDF file if not uploaded already
    public async Task<ValidationResult> UpdateAsync(Contract contract, IFormFile? file = null)
    {
        var existing = await _repo.GetByIdAsync(contract.Id); // load existing contract
        if (existing is null)
            return ValidationResult.Failure("Contract not found.");

        var dateValidation = EnsureValidDateRange(contract.StartDate, contract.EndDate);
        if (!dateValidation.IsValid)
            return dateValidation;

        // Update fields
        existing.Name = contract.Name;
        existing.StartDate = contract.StartDate;
        existing.EndDate = contract.EndDate;
        existing.Status = contract.Status;
        existing.State = ContractStateFactory.Create(existing.Status);
        existing.ClientId = contract.ClientId;
        existing.ServiceLevel = contract.ServiceLevel;

        // File is immutable once set —> only allow upload if there is no existing file
        if (file is not null && string.IsNullOrEmpty(existing.StoredFileName))
        {
            try
            {
                var result = await _fileStorage.SaveAsync(file); // save new file to disk
                existing.StoredFileName = result.StoredFileName;
                existing.OriginalFileName = result.OriginalFileName;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                return ValidationResult.Failure(ex.Message); // return file validation errors to controller
            }
        }

        await _repo.UpdateAsync(existing);
        return ValidationResult.Success();
    }

    // Updates only the status of a contract
    public async Task<ValidationResult> UpdateStatusAsync(int id, ContractStatus newStatus)
    {
        var contract = await _repo.GetByIdAsync(id);
        if (contract == null)
            return ValidationResult.Failure("Contract not found.");

        contract.Status = newStatus;

        contract.State = ContractStateFactory.Create(contract.Status);

        await _repo.UpdateAsync(contract);
        return ValidationResult.Success();
    }

    // Deletes a contract only when it has zero service requests. Cascades to the attached PDF on disk.
    public async Task<ValidationResult> DeleteAsync(int id)
    {
        var contract = await _repo.GetByIdWithServiceRequestsAsync(id);
        if (contract is null)
            return ValidationResult.Failure("Contract not found.");

        if (contract.ServiceRequests.Any())
            return ValidationResult.Failure(
                $"Cannot delete contract — it has {contract.ServiceRequests.Count} service request(s). Delete those first.");

        // Delete file on disk before removing DB record
        if (!string.IsNullOrEmpty(contract.StoredFileName))
            _fileStorage.Delete(contract.StoredFileName);

        await _repo.DeleteAsync(id);
        return ValidationResult.Success();
    }

    // LINQ filter -> any combination of status, start date, end date
    public async Task<List<Contract>> SearchAsync(ContractStatus? status, DateTime? from, DateTime? to)
    {
        var contracts = await _repo.GetByStatusAndDateRangeAsync(status, from, to);

        foreach (var c in contracts)
            c.State = ContractStateFactory.Create(c.Status);

        return contracts;
    }

    // Returns all contracts belonging to a specific client -> Client-role scoping
    public async Task<List<Contract>> GetByClientIdAsync(int clientId)
    {
        var contracts = await _repo.GetByClientIdAsync(clientId);
        foreach (var c in contracts)
            c.State = ContractStateFactory.Create(c.Status);
        return contracts;
    }

    // Helper method to validate that "from" date is not later than "to" date for search filters
    public ValidationResult ValidateSearchRange(DateTime? from, DateTime? to)
    {
        if (from.HasValue && to.HasValue && from.Value > to.Value)
            return ValidationResult.Failure("From date cannot be later than To date.");

        return ValidationResult.Success();
    }

    // Private helper to ensure start date is before end date for contract creation/updating
    private static ValidationResult EnsureValidDateRange(DateTime startDate, DateTime endDate)
    {
        if (endDate < startDate)
            return ValidationResult.Failure("End date must be on or after the Start date.");

        return ValidationResult.Success();
    }
}