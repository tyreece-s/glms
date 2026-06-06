using GLMS.API.DTOs;
using GLMS.API.ViewModels;

namespace GLMS.API.Services;

// Interface for authentication service that defines methods for user registration and login.

public interface IAuthService
{
    Task<AuthOperationResult> RegisterAsync(AuthViewModel model);
    Task<AuthOperationResult> LoginAsync(AuthViewModel model);
}
