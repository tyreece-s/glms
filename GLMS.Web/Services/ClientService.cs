using GLMS.Web.Models;
using GLMS.Web.Repositories;

namespace GLMS.Web.Services;

// ClientService.cs
// Concrete implementation of IClientService
// -> Thin wrapper over IClientRepository — no business rules on clients
// -> Controllers never touch repositories, they go through this service

public class ClientService : IClientService
{
    private readonly IClientRepository _repo;

    // IClientRepository injected by DI — never instantiated directly
    public ClientService(IClientRepository repo)
    {
        _repo = repo;
    }

    public Task<List<Client>> GetAllAsync() => _repo.GetAllAsync();

    public Task<Client?> GetByIdAsync(int id) => _repo.GetByIdAsync(id);

    public Task AddAsync(Client client) => _repo.AddAsync(client);

    public Task UpdateAsync(Client client) => _repo.UpdateAsync(client);

    public Task DeleteAsync(int id) => _repo.DeleteAsync(id);
}