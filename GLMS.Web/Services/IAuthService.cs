using GLMS.Web.DTOs;
using GLMS.Web.ViewModels;

namespace GLMS.Web.Services;

// Interface for authentication service that defines methods for user registration and login.

public interface IAuthService
{
    Task<AuthOperationResult> RegisterAsync(AuthViewModel model);
    Task<AuthOperationResult> LoginAsync(AuthViewModel model);
}
