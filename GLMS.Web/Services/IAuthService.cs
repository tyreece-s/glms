using GLMS.Web.ViewModels;

namespace GLMS.Web.Services;

/*
IAuthService:
-> Abstracts POST /api/auth/login and POST /api/auth/register calls
-> Returns (IsSuccess, Token, Error) so the controller can set the auth cookie or display an error
*/
public interface IAuthService
{
    Task<(bool IsSuccess, string? Token, string? Error)> LoginAsync(AuthViewModel model);
    Task<(bool IsSuccess, string? Token, string? Error)> RegisterAsync(AuthViewModel model);
}
