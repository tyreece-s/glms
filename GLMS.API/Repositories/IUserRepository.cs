using GLMS.API.Models;

namespace GLMS.API.Repositories;

// Repository interface for performing database operations related to users.
public interface IUserRepository
{
    Task AddAsync(User user);
    Task<User?> GetByFirebaseUuidAsync(string firebaseUuid);
    Task<List<User>> GetAllAsync();
    Task<User?> GetByIdAsync(int id);
    Task UpdateAsync(User user);
    Task DeleteAsync(int id);
    Task<User?> GetByClientIdAsync(int clientId);
}
