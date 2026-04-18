using GLMS.Web.Models;

namespace GLMS.Web.Repositories;

// Interface which defines the data access contract for ServiceRequest entities
// -> standard CRUD + one relationship-specific query method
// -> GetByContractIdAsync -> loads all requests belonging to a given contract
//    -> filter happens at DB level via SQL WHERE, not in memory
// -> service layer depends on this abstraction, never on the concrete EF class

public interface IServiceRequestRepository
{
    // Returns all service requests —> used by admin list views
    Task<List<ServiceRequest>> GetAllAsync();

    // Returns a single service request by primary key —> returns null if not found
    Task<ServiceRequest?> GetByIdAsync(int id);

    // Returns all service requests linked to a specific contract
    // -> used on the Contract detail page to show associated requests
    Task<List<ServiceRequest>> GetByContractIdAsync(int contractId);

    // Saves a new service request to the database
    Task AddAsync(ServiceRequest serviceRequest);

    // Marks an existing service request as modified and saves changes
    Task UpdateAsync(ServiceRequest serviceRequest);

    // Removes a service request from the database by primary key
    Task DeleteAsync(int id);
}