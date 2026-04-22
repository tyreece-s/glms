using GLMS.Web.Models;

namespace GLMS.Web.Services;

// Interface for user service that defines methods for adding a user and retrieving a user by their Firebase UUID. 

public interface IUserService
{
    Task AddAsync(User user);
    Task<User?> GetByFirebaseUuidAsync(string firebaseUuid);
}
