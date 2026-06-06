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
public class ClientsController(IClientService clients) : ControllerBase
{
    private readonly IClientService _clients = clients;

    // GET /api/clients —> list all clients -> 200 OK
    [HttpGet]
    [Authorize(Policy = "SalesOrAbove")]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _clients.GetAllAsync());
    }

    // GET /api/clients/{id} -> single client with their contracts -> 200 OK | 404 Not Found
    [HttpGet("{id:int}")]
    [Authorize(Policy = "SalesOrAbove")]
    public async Task<IActionResult> GetById(int id)
    {
        var client = await _clients.GetByIdWithContractsAsync(id);
        if (client is null) return NotFound();
        return Ok(client);
    }

    // POST /api/clients —> create a new client -> 201 Created | 400 Bad Request
    [HttpPost]
    [Authorize(Policy = "ManagerOrAbove")]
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

    // PUT /api/clients/{id} —> update an existing client -> 204 No Content | 400 Bad Request | 404 Not Found
    [HttpPut("{id:int}")]
    [Authorize(Policy = "ManagerOrAbove")]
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

    // DELETE /api/clients/{id} —> confirmed deletion -> 204 No Content | 409 Conflict (client has contracts)
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "ManagerOrAbove")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _clients.DeleteAsync(id);
        if (!result.IsValid)
            return Conflict(new { error = result.ErrorMessage });
        return NoContent();
    }
}
