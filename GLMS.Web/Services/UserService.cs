using GLMS.Web.Models;
using GLMS.Web.Repositories;

namespace GLMS.Web.Services;

// Service for managing user-related operations, such as adding a new user and retrieving a user by their Firebase UUID.

public class UserService(IUserRepository repo) : IUserService
{
    private readonly IUserRepository _repo = repo;

    public Task AddAsync(User user) => _repo.AddAsync(user);

    public Task<User?> GetByFirebaseUuidAsync(string firebaseUuid) => _repo.GetByFirebaseUuidAsync(firebaseUuid);
}
