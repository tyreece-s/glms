using GLMS.API.DTOs;
using GLMS.API.Models;
using GLMS.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GLMS.API.Controllers;

/*
ClientsController (API):
-> Handles HTTP requests for Client actions (JeremyLikness, 2026)
-> Receives a request, calls the service, returns JSON (Oussama Belhadi, 2025)
*/

[ApiController]
[Route("api/clients")]
[Produces("application/json")]
public class ClientsController(IClientService clients) : ControllerBase
{
    private readonly IClientService _clients = clients;

    /// <summary>Retrieve all clients.</summary>
    /// <returns>Array of client records.</returns>
    [HttpGet]
    [Authorize(Policy = "SalesOrAbove")]
    [ProducesResponseType(typeof(IEnumerable<Client>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _clients.GetAllAsync());
    }

    /// <summary>Retrieve a single client by ID including their associated contracts.</summary>
    /// <param name="id">The client identifier.</param>
    /// <returns>The client record with contracts, or 404 if not found.</returns>
    [HttpGet("{id:int}")]
    [Authorize(Policy = "SalesOrAbove")]
    [ProducesResponseType(typeof(Client), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var client = await _clients.GetByIdWithContractsAsync(id);
        if (client is null) return NotFound();
        return Ok(client);
    }

    /// <summary>Create a new client.</summary>
    /// <param name="dto">Client name, email, phone, address, and region.</param>
    /// <returns>The created client with its assigned ID.</returns>
    [HttpPost]
    [Authorize(Policy = "ManagerOrAbove")]
    [ProducesResponseType(typeof(Client), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(ClientDto dto)
    {
        if (!ModelState.IsValid) // validates the model based on data annotations e.g. [Required] etc. (tdykstra, 2025b)
            return BadRequest(ModelState);

        var client = new Client
        {
            Name = dto.Name,
            Email = dto.Email,
            PhoneNumber = dto.PhoneNumber,
            Address = dto.Address,
            Region = dto.Region
        };

        await _clients.AddAsync(client);
        return CreatedAtAction(nameof(GetById), new { id = client.Id }, client);
    }

    /// <summary>Update an existing client's details.</summary>
    /// <param name="id">The client identifier.</param>
    /// <param name="dto">Updated client fields.</param>
    [HttpPut("{id:int}")]
    [Authorize(Policy = "ManagerOrAbove")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, ClientDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var existing = await _clients.GetByIdAsync(id);
        if (existing is null) return NotFound();

        existing.Name = dto.Name;
        existing.Email = dto.Email;
        existing.PhoneNumber = dto.PhoneNumber;
        existing.Address = dto.Address;
        existing.Region = dto.Region;

        await _clients.UpdateAsync(existing);
        return NoContent();
    }

    /// <summary>Delete a client. Fails with 409 if the client still has contracts — delete those first.</summary>
    /// <param name="id">The client identifier.</param>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "ManagerOrAbove")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var existing = await _clients.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var result = await _clients.DeleteAsync(id);
        if (!result.IsValid)
            return Conflict(new { error = result.ErrorMessage });
        return NoContent();
    }
}
