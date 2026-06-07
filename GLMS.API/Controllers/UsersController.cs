using System.Security.Claims;
using GLMS.API.DTOs;
using GLMS.API.Enums;
using GLMS.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GLMS.API.Controllers;

/*
UsersController (API):
-> Handles HTTP requests for User actions (JeremyLikness, 2026)
-> Receives a request, calls the service, returns JSON (Oussama Belhadi, 2025)
-> /profile resolves the caller via the JWT NameIdentifier claim
*/

[ApiController]
[Route("api/users")]
[Produces("application/json")]
public class UsersController(IUserService users, IFirebaseAdminService firebase) : ControllerBase
{
    private readonly IUserService _users = users;
    private readonly IFirebaseAdminService _firebase = firebase;

    /// <summary>Retrieve all registered users. Admin only.</summary>
    /// <returns>Array of user records.</returns>
    [HttpGet]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(IEnumerable<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll()
    {
        var all = await _users.GetAllAsync();
        var dtos = all.Select(u => new UserDto
        {
            Id = u.Id,
            Name = u.Name,
            Username = u.Username,
            Email = u.Email,
            Role = u.Role.ToString(),
            ClientId = u.ClientId
        });
        return Ok(dtos);
    }

    /// <summary>Retrieve the profile of the currently authenticated user. Accessible to all authenticated users including Unassigned.</summary>
    /// <returns>The caller's user record, or 404 if no local profile exists for the JWT subject.</returns>
    // -> [Authorize] rather than a named policy so Unassigned users can read their own profile (MVC needs it for the holding-page redirect)
    [HttpGet("profile")]
    [Authorize]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Profile()
    {
        var firebaseUuid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (firebaseUuid is null) return Unauthorized();

        var user = await _users.GetByFirebaseUuidAsync(firebaseUuid);
        if (user is null) return NotFound();

        return Ok(new UserDto
        {
            Id = user.Id,
            Name = user.Name,
            Username = user.Username,
            Email = user.Email,
            Role = user.Role.ToString(),
            ClientId = user.ClientId
        });
    }

    /// <summary>Assign a role to a user. When assigning the Client role, a ClientId must be provided to scope that user's data access.</summary>
    /// <param name="id">The user identifier.</param>
    /// <param name="dto">Target role and optional ClientId (required when role is Client).</param>
    [HttpPatch("{id:int}/role")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AssignRole(int id, AssignRoleDto dto)
    {
        if (!ModelState.IsValid) // validates the model based on data annotations e.g. [Required] etc. (tdykstra, 2025b)
            return BadRequest(ModelState);

        /* Client role requires a ClientId to scope data access */
        if (dto.Role == UserRole.Client && dto.ClientId is null)
            return BadRequest(new { error = "ClientId is required when assigning the Client role." });

        var user = await _users.GetByIdAsync(id);
        if (user is null) return NotFound();

        await _users.UpdateRoleAsync(id, dto.Role);
        await _users.AssignClientAsync(id, dto.Role == UserRole.Client ? dto.ClientId : null);

        return NoContent();
    }

    /// <summary>Delete a user's local database profile and their Firebase account. Admin only.</summary>
    /// <param name="id">The user identifier.</param>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _users.GetByIdAsync(id);
        if (user is null) return NotFound();

        /* Remove Firebase account first so orphan accounts cannot accumulate in CI/CD runs */
        await _firebase.DeleteUserAsync(user.FirebaseUuid);
        await _users.DeleteAsync(id);
        return NoContent();
    }
}
