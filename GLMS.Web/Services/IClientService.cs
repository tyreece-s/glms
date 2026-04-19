using GLMS.Web.Models;

namespace GLMS.Web.Services;

// IClientService.cs
// Service interface for all client operations
// -> Controllers depend on this abstraction, never on ClientService directly
// -> Enables mocking in tests and clean DI registration in Program.cs

public interface IClientService
{
    // Standard async CRUD — mirrors repository but lives at business logic level
    Task<List<Client>> GetAllAsync();
    Task<Client?> GetByIdAsync(int id);
    Task AddAsync(Client client);
    Task UpdateAsync(Client client);
    Task DeleteAsync(int id);
}