using GLMS.API.Data;
using GLMS.API.Models;
using Microsoft.EntityFrameworkCore;

namespace GLMS.API.Repositories;

// Repository implementation for performing database operations related to users.

public class UserRepository(GlmsDbContext db) : IUserRepository
{
    private readonly GlmsDbContext _db = db;

    public async Task AddAsync(User user)
    {
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
    }

    public Task<User?> GetByFirebaseUuidAsync(string firebaseUuid)
    {
        return _db.Users.FirstOrDefaultAsync(u => u.FirebaseUuid == firebaseUuid);
    }

    public async Task<List<User>> GetAllAsync()
    {
        return await _db.Users.OrderBy(u => u.Name).ToListAsync();
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        return await _db.Users.FindAsync(id);
    }

    public async Task UpdateAsync(User user)
    {
        _db.Users.Update(user);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user is not null)
        {
            _db.Users.Remove(user);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<User?> GetByClientIdAsync(int clientId)
    {
        return await _db.Users.FirstOrDefaultAsync(u => u.ClientId == clientId);
    }
}
