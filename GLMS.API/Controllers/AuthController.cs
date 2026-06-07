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
[Produces("application/json")]
public class AuthController(IAuthService authService) : ControllerBase
{
    private readonly IAuthService _authService = authService;

    /// <summary>Register a new user account. The created user starts with the Unassigned role until an Admin assigns one.</summary>
    /// <param name="model">Email, password, name, and username for the new account.</param>
    /// <returns>JWT token, userId, and firebaseUuid for the created account.</returns>
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(AuthViewModel model)
    {
        if (!ModelState.IsValid) // validates the model based on data annotations e.g. [Required] etc. (tdykstra, 2025b)
            return BadRequest(ModelState);

        var result = await _authService.RegisterAsync(model);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.ErrorMessage });

        return StatusCode(StatusCodes.Status201Created,
            new { token = result.Token, userId = result.UserId, firebaseUuid = result.FirebaseUuid });
    }

    /// <summary>Authenticate an existing user and receive a signed JWT.</summary>
    /// <param name="model">Email and password of the account to authenticate.</param>
    /// <returns>JWT token, userId, and firebaseUuid for the authenticated account.</returns>
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(AuthViewModel model)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _authService.LoginAsync(model);
        if (!result.IsSuccess)
            return Unauthorized(new { error = result.ErrorMessage });

        return Ok(new { token = result.Token, userId = result.UserId, firebaseUuid = result.FirebaseUuid });
    }
}
