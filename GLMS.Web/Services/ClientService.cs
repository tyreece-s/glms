using GLMS.Web.DTOs;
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
    public Task<Client?> GetByIdWithContractsAsync(int id) => _repo.GetByIdWithContractsAsync(id);

    public Task AddAsync(Client client) => _repo.AddAsync(client);

    public Task UpdateAsync(Client client) => _repo.UpdateAsync(client);

    // Cannot delete a client if they have any contracts. ValidationResult returned to controller to render failure on Delete view.
    public async Task<ValidationResult> DeleteAsync(int id)
    {
        var client = await _repo.GetByIdWithContractsAsync(id);
        if (client is null)
            return ValidationResult.Failure("Client not found.");

        if (client.Contracts.Any())
            return ValidationResult.Failure(
                $"Cannot delete client — they have {client.Contracts.Count} contract(s). Delete those first.");

        await _repo.DeleteAsync(id);
        return ValidationResult.Success();
    }
}
