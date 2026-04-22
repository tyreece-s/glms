using GLMS.Web.Models;

namespace GLMS.Web.Repositories;

// Repository interface for performing database operations related to users.
public interface IUserRepository
{
    Task AddAsync(User user);
    Task<User?> GetByFirebaseUuidAsync(string firebaseUuid);
}
