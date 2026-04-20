using GLMS.Web.Models;
using GLMS.Web.Repositories;

namespace GLMS.Web.Services;

/*
Concrete implementation of IClientService:
-> Thin orchestration layer which hands over all data operations to IClientRepository (tdykstra, n.d.).
-> DI of IClientRepository via constructor (gewarren, 2026a).
-> Business logic can be swapped or expanded here without affecting controllers or repositories (Kaan Celiker, 2024).
*/

public class ClientService(IClientRepository repo) : IClientService
{
    private readonly IClientRepository _repo = repo; // instance of repository injected via constructor

    // All Client Operations delegated to repository
    public Task<List<Client>> GetAllAsync() => _repo.GetAllAsync();

    public Task<Client?> GetByIdAsync(int id) => _repo.GetByIdAsync(id);

    public Task AddAsync(Client client) => _repo.AddAsync(client);

    public Task UpdateAsync(Client client) => _repo.UpdateAsync(client);

    public Task DeleteAsync(int id) => _repo.DeleteAsync(id);
}