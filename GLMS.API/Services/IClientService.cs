using GLMS.API.DTOs;
using GLMS.API.Models;

namespace GLMS.API.Services;

/* 
Service Interface for Client:
-> Defines the business logic layer for Client operations (tdykstra, 2024a).
-> Controllers depend on this abstraction and never on IClientRepository (tdykstra, 2024a).
-> Facilitates mocking in tests and TDD (Rahman, 2020).
-> Async methods to support non-blocking I/O operations accross the application (BillWagner, n.d.) 
*/

public interface IClientService
{
    // All Client Operations
    Task<List<Client>> GetAllAsync();
    Task<Client?> GetByIdAsync(int id);
    Task<Client?> GetByIdWithContractsAsync(int id);
    Task AddAsync(Client client);
    Task UpdateAsync(Client client);

    // Deletes a client only when they have zero contracts.
    Task<ValidationResult> DeleteAsync(int id);
}