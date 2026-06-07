using GLMS.API.Enums;
using GLMS.API.Models;
using GLMS.API.Repositories;

namespace GLMS.API.Services;

// Service for managing user-related operations, such as adding a new user and retrieving a user by their Firebase UUID.

public class UserService(IUserRepository repo) : IUserService
{
    private readonly IUserRepository _repo = repo;

    public Task AddAsync(User user) => _repo.AddAsync(user);

    public Task<User?> GetByFirebaseUuidAsync(string firebaseUuid) => _repo.GetByFirebaseUuidAsync(firebaseUuid);

    public Task<List<User>> GetAllAsync() => _repo.GetAllAsync();

    public Task<User?> GetByIdAsync(int id) => _repo.GetByIdAsync(id);

    public async Task UpdateRoleAsync(int id, UserRole newRole)
    {
        var user = await _repo.GetByIdAsync(id);
        if (user is null) return;
        user.Role = newRole;
        await _repo.UpdateAsync(user);
    }

    public async Task AssignClientAsync(int id, int? clientId)
    {
        var user = await _repo.GetByIdAsync(id);
        if (user is null) return;
        user.ClientId = clientId;
        await _repo.UpdateAsync(user);
    }

    public Task DeleteAsync(int id) => _repo.DeleteAsync(id);
}
