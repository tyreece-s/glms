using GLMS.Web.Models;
using GLMS.Web.Models.Enums;
using GLMS.Web.Patterns.State;
using GLMS.Web.Repositories;

namespace GLMS.Web.Services;

// ContractService.cs
// Concrete implementation of IContractService
// -> Critical responsibility: every contract returned has State hydrated via ContractStateFactory
// -> Without this, ContractStatusHandler in the CoR chain always fails with "state not resolved"
// -> Owns file lifecycle: saves PDF on create, deletes from disk on contract delete

public class ContractService(IContractRepository repo, IFileStorageService fileStorage) : IContractService
{
    private readonly IContractRepository _repo = repo;
    private readonly IFileStorageService _fileStorage = fileStorage;

    public async Task<List<Contract>> GetAllAsync()
    {
        var contracts = await _repo.GetAllAsync();

        // Hydrate State on every contract — EF never sets [NotMapped] properties
        foreach (var c in contracts)
            c.State = ContractStateFactory.Create(c.Status);

        return contracts;
    }

    public async Task<Contract?> GetByIdAsync(int id)
    {
        var contract = await _repo.GetByIdAsync(id);
        if (contract != null)
            contract.State = ContractStateFactory.Create(contract.Status);

        return contract;
    }

    public async Task<Contract?> GetByIdWithClientAsync(int id)
    {
        // -> Eager loads Client navigation property for views that display client name
        var contract = await _repo.GetByIdWithClientAsync(id);
        if (contract != null)
            contract.State = ContractStateFactory.Create(contract.Status);

        return contract;
    }

    public async Task AddAsync(Contract contract, IFormFile? file = null)
    {
        if (file != null)
        {
            // -> Save PDF to disk, store UUID name + original name on the contract
            var result = await _fileStorage.SaveAsync(file);
            contract.StoredFileName = result.StoredFileName;
            contract.OriginalFileName = result.OriginalFileName;
        }

        await _repo.AddAsync(contract);
    }

    public async Task UpdateAsync(Contract contract, IFormFile? file = null)
    {
        // -> File is immutable once set — only saves if no file currently exists
        // -> Preserves audit trail: original signed agreement cannot be silently overwritten
        if (file != null && string.IsNullOrEmpty(contract.StoredFileName))
        {
            var result = await _fileStorage.SaveAsync(file);
            contract.StoredFileName = result.StoredFileName;
            contract.OriginalFileName = result.OriginalFileName;
        }

        await _repo.UpdateAsync(contract);
    }

    public async Task UpdateStatusAsync(int id, ContractStatus newStatus)
    {
        var contract = await _repo.GetByIdAsync(id);
        if (contract == null) return;

        contract.Status = newStatus;

        // -> Re-hydrate State to reflect the new status immediately
        contract.State = ContractStateFactory.Create(contract.Status);

        await _repo.UpdateAsync(contract);
    }

    public async Task DeleteAsync(int id)
    {
        var contract = await _repo.GetByIdAsync(id);
        if (contract == null) return;

        // -> Clean up disk file before removing DB record
        // -> Prevents orphaned files accumulating on the server
        if (!string.IsNullOrEmpty(contract.StoredFileName))
            _fileStorage.Delete(contract.StoredFileName);

        await _repo.DeleteAsync(id);
    }

    public async Task<List<Contract>> SearchAsync(
        ContractStatus? status, DateTime? from, DateTime? to)
    {
        var contracts = await _repo.GetByStatusAndDateRangeAsync(status, from, to);

        // -> Hydrate State on search results too — views may check CanCreateServiceRequest()
        foreach (var c in contracts)
            c.State = ContractStateFactory.Create(c.Status);

        return contracts;
    }
}