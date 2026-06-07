using GLMS.API.Enums;
using GLMS.API.Models;

namespace GLMS.API.Services;

// Interface for user service operations — authentication helpers plus role/client management for Part 3.

public interface IUserService
{
    Task AddAsync(User user);
    Task<User?> GetByFirebaseUuidAsync(string firebaseUuid);
    Task<List<User>> GetAllAsync();
    Task<User?> GetByIdAsync(int id);
    Task UpdateRoleAsync(int id, UserRole newRole);
    Task AssignClientAsync(int id, int? clientId);
    Task DeleteAsync(int id);
}
