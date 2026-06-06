using GLMS.API.Models;

namespace GLMS.API.Repositories;

/*
Repository Interface for ServiceRequest:
-> Defines the data access behaviour + specific queries for ServiceRequest entities.
*/

public interface IServiceRequestRepository
{
    // Returns all service requests
    Task<List<ServiceRequest>> GetAllAsync();

    // Returns a single service request by primary key
    Task<ServiceRequest?> GetByIdAsync(int id);

    // Returns all service requests linked to a specific contract
    Task<List<ServiceRequest>> GetByContractIdAsync(int contractId);

    // Returns all service requests whose parent contract belongs to a specific client -> Client-role scoping
    Task<List<ServiceRequest>> GetByClientIdAsync(int clientId);

    // Saves a new service request to the database
    Task AddAsync(ServiceRequest serviceRequest);

    // Updates an existing service request in the database
    Task UpdateAsync(ServiceRequest serviceRequest);

    // Removes a service request from the database by primary key
    Task DeleteAsync(int id);
}