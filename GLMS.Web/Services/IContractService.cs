using GLMS.Web.Models;
using GLMS.Web.Models.Enums;

namespace GLMS.Web.Services;

// IContractService.cs
// Service interface for all contract operations
// -> Contracts have real workflow rules — this is not a thin wrapper
// -> Any contract returned from here has its State property hydrated, 
//    -> meaning its state property is set to a concrete IContractState object via ContractStateFactory
// -> Controllers and anything needing contract status depend on this abstraction

public interface IContractService
{
    Task<List<Contract>> GetAllAsync();

    // -> Returns contract with State property set via ContractStateFactory
    Task<Contract?> GetByIdAsync(int id);

    // -> Eager loads Client navigation property for display purposes
    Task<Contract?> GetByIdWithClientAsync(int id);

    // -> Creates contract and optionally saves an attached PDF file
    Task AddAsync(Contract contract, IFormFile? file = null);

    Task UpdateAsync(Contract contract, IFormFile? file = null);

    // -> Transitions contract to a new status and persists
    Task UpdateStatusAsync(int id, ContractStatus newStatus);

    // -> Deletes contract and removes its PDF from disk if one exists
    Task DeleteAsync(int id);

    // -> LINQ filter: any combination of status, start date, end date
    Task<List<Contract>> SearchAsync(ContractStatus? status, DateTime? from, DateTime? to);
}