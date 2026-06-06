using GLMS.Web.Models;

namespace GLMS.Web.Services;

/*
IClientService:
-> Abstracts all /api/clients/* HTTP calls
-> Returns typed model objects for reads and error strings/tuples for writes
*/
public interface IClientService
{
    Task<List<Client>> GetAllAsync();
    Task<Client?> GetByIdAsync(int id);
    Task<Client?> GetByIdWithContractsAsync(int id);
    Task<string?> AddAsync(Client client);
    Task<string?> UpdateAsync(int id, Client client);
    Task<(bool IsValid, string ErrorMessage)> DeleteAsync(int id);
}
