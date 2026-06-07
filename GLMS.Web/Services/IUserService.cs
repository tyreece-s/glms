using GLMS.Web.Models;

namespace GLMS.Web.Services;

/*
IUserService:
-> Abstracts /api/users/* HTTP calls
-> Used for admin user management and profile retrieval
*/
public interface IUserService
{
    Task<List<UserModel>> GetAllAsync();
    Task<UserModel?> GetProfileAsync();
    Task<string?> AssignRoleAsync(int id, string role, int? clientId);
    Task<string?> DeleteAsync(int id);
}
