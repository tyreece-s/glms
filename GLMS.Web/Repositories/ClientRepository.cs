using GLMS.Web.Data;
using GLMS.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace GLMS.Web.Repositories;

/* 
Concrete implementation of IClientRepository
-> All CRUD for Client entities happens here (tdykstra, n.d.).
-> Dependancy Injection (DI) of GlmsDbContext via constructor from Program.cs (gewarren, 2026a).
-> Swap database providers or mock this repository for testing,
   without changing the service or controller layers here (tdykstra, n.d.).
-> Async methods to support non-blocking I/O operations accross the application (BillWagner, n.d.)
*/

public class ClientRepository(GlmsDbContext db) : IClientRepository
{
    private readonly GlmsDbContext _db = db; // instance of db context injected via constructor

    // Fetch all clients ordered by name
    public async Task<List<Client>> GetAllAsync()
    {
        return await _db.Clients
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    // Fetch a single client by PK
    public async Task<Client?> GetByIdAsync(int id)
    {
        return await _db.Clients.FindAsync(id);
    }

    // Fetch a single client with its Contracts eager-loaded
    // -> Service layer uses .Contracts.Any() to enforce the delete-guard rule
    public async Task<Client?> GetByIdWithContractsAsync(int id)
    {
        return await _db.Clients
            .Include(c => c.Contracts)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    // Add a new client
    public async Task AddAsync(Client client)
    {
        _db.Clients.Add(client);
        await _db.SaveChangesAsync();
    }

    // Update an existing client
    public async Task UpdateAsync(Client client)
    {
        _db.Clients.Update(client);
        await _db.SaveChangesAsync();
    }

    // Finds and removes a client by PK if it exists
    public async Task DeleteAsync(int id)
    {
        var client = await _db.Clients.FindAsync(id);
        if (client is not null)
        {
            _db.Clients.Remove(client);
            await _db.SaveChangesAsync();
        }
    }
}