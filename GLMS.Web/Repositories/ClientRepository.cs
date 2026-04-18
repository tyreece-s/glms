using GLMS.Web.Data;
using GLMS.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace GLMS.Web.Repositories;

// Concrete implementation of IClientRepository
// -> all data access for Client entities lives here, nowhere else
// -> GlmsDbContext is the only dependency -> injected via constructor
// -> all methods are async -> thread never blocks waiting for SQL (LU4: async/await)
// -> service layer holds IClientRepository, never this concrete class
//    -> swap database provider here without touching any service or controller

public class ClientRepository(GlmsDbContext db) : IClientRepository
{
    private readonly GlmsDbContext _db = db;

    // Fetches all clients ordered by name -> predictable display order in views
    public async Task<List<Client>> GetAllAsync()
    {
        return await _db.Clients
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    // Fetches a single client by PK -> returns null if not found (caller handles the null)
    public async Task<Client?> GetByIdAsync(int id)
    {
        return await _db.Clients.FindAsync(id);
    }

    // Adds a new client and commits the transaction
    public async Task AddAsync(Client client)
    {
        _db.Clients.Add(client);
        await _db.SaveChangesAsync();
    }

    // Marks the client entity as modified and commits the transaction
    public async Task UpdateAsync(Client client)
    {
        _db.Clients.Update(client);
        await _db.SaveChangesAsync();
    }

    // Finds and removes a client by PK -> no-op if client does not exist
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