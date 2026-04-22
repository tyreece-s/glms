using GLMS.Web.Data;
using GLMS.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace GLMS.Web.Repositories;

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
}
