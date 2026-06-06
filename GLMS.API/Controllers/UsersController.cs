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
public class UsersController(IUserService users) : ControllerBase
{
    private readonly IUserService _users = users;

    // GET /api/users —> list all users -> 200 OK
    [HttpGet]
    [Authorize(Policy = "ManagerOrAbove")]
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

    // GET /api/users/profile -> details of the currently authenticated user -> 200 OK | 401 Unauthorized | 404 Not Found
    // -> [Authorize] rather than a named policy so Unassigned users can read their own profile (MVC needs it for the holding-page redirect)
    [HttpGet("profile")]
    [Authorize]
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

    // PATCH /api/users/{id}/role -> assign a role and optionally link a ClientId -> 204 No Content | 400 Bad Request | 404 Not Found
    [HttpPatch("{id:int}/role")]
    [Authorize(Policy = "AdminOnly")]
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
}
