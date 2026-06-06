using GLMS.API.Models;
using GLMS.API.Enums;

namespace GLMS.API.Repositories;

/* 
Repository Interface for Contract:
-> Defines the data access behaviour + specific queries for Contract entities.
*/

public interface IContractRepository
{
    // Returns all contracts
    Task<List<Contract>> GetAllAsync();

    // Returns a single contract by primary key
    Task<Contract?> GetByIdAsync(int id);

    // Returns a contract with its related Client
    Task<Contract?> GetByIdWithClientAsync(int id);

    // Returns a contract with its ServiceRequests eager-loaded
    // -> Used by the delete-guard rule: a contract with any service request may not be deleted
    Task<Contract?> GetByIdWithServiceRequestsAsync(int id);

    // LINQ filter for filtering by Status and/or Start/End date range
    // -> params optional, any combination of these filters allowed
    Task<List<Contract>> GetByStatusAndDateRangeAsync(ContractStatus? status, DateTime? from, DateTime? to);

    // Returns all contracts belonging to a specific client -> used for Client-role scoping
    Task<List<Contract>> GetByClientIdAsync(int clientId);

    // Saves a new contract to the database
    Task AddAsync(Contract contract);

    // Updates an existing contract in the database
    Task UpdateAsync(Contract contract);

    // Removes a contract from the database by primary key
    Task DeleteAsync(int id);
}