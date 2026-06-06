using GLMS.API.Services;
using GLMS.API.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GLMS.API.Controllers;

/*
AuthController:
-> Handles HTTP requests for authentication actions (JeremyLikness, 2026)
-> Delegates authentication business logic to AuthService
-> Returns JSON responses with JWT tokens on success, or error messages on failure
*/

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController(IAuthService authService) : ControllerBase
{
    private readonly IAuthService _authService = authService;

    // POST /api/auth/register -> creates Firebase account and local user row -> 200 OK { token } | 400 Bad Request
    [HttpPost("register")]
    public async Task<IActionResult> Register(AuthViewModel model)
    {
        if (!ModelState.IsValid) // validates the model based on data annotations e.g. [Required] etc. (tdykstra, 2025b)
            return BadRequest(ModelState);

        var result = await _authService.RegisterAsync(model);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.ErrorMessage });

        return Ok(new { token = result.Token });
    }

    // POST /api/auth/login -> validates Firebase credentials and returns JWT -> 200 OK { token } | 400 Bad Request | 401 Unauthorized
    [HttpPost("login")]
    public async Task<IActionResult> Login(AuthViewModel model)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _authService.LoginAsync(model);
        if (!result.IsSuccess)
            return Unauthorized(new { error = result.ErrorMessage });

        return Ok(new { token = result.Token });
    }
}
