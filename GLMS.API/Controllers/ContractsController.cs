using System.Security.Claims;
using GLMS.API.DTOs;
using GLMS.API.Enums;
using GLMS.API.Models;
using GLMS.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GLMS.API.Controllers;

/*
ContractsController (API):
-> Handles HTTP requests for Contract actions (JeremyLikness, 2026)
-> Uses FileStorageService to serve file downloads
-> Client-role callers receive only contracts scoped to their ClientId (Plan.md §Role system)
*/

[ApiController]
[Route("api/contracts")]
public class ContractsController(
    IContractService contracts,
    IFileStorageService fileStorage) : ControllerBase
{
    private readonly IContractService _contracts = contracts;
    private readonly IFileStorageService _fileStorage = fileStorage; // injected to build file responses for Download action (Oussama Belhadi, 2025)

    /* Reads the caller's role from the JWT Role claim */
    private string? CallerRole() => User.FindFirstValue(ClaimTypes.Role);

    /* Reads the caller's linked ClientId from the custom "clientId" JWT claim -> present only when Role == Client */
    private int? CallerClientId()
    {
        var raw = User.FindFirstValue("clientId");
        return int.TryParse(raw, out var id) ? id : null;
    }

    // GET /api/contracts?status=Active&from=2025-01-01&to=2025-12-31 -> list all contracts, optionally filtered -> 200 OK | 400 Bad Request
    [HttpGet]
    [Authorize(Policy = "Assigned")]
    public async Task<IActionResult> GetAll(
        [FromQuery] ContractStatus? status,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
    {
        /* Client role -> ignore search params, return only their scoped contracts */
        if (CallerRole() == "Client")
        {
            var clientId = CallerClientId();
            if (clientId is null) return Forbid();
            return Ok(await _contracts.GetByClientIdAsync(clientId.Value));
        }

        if (status.HasValue || from.HasValue || to.HasValue)
        {
            var rangeCheck = _contracts.ValidateSearchRange(from, to);
            if (!rangeCheck.IsValid)
                return BadRequest(new { error = rangeCheck.ErrorMessage });

            return Ok(await _contracts.SearchAsync(status, from, to));
        }

        return Ok(await _contracts.GetAllAsync());
    }

    // GET /api/contracts/{id} -> single contract with its related Client -> 200 OK | 403 Forbidden | 404 Not Found
    [HttpGet("{id:int}")]
    [Authorize(Policy = "Assigned")]
    public async Task<IActionResult> GetById(int id)
    {
        var contract = await _contracts.GetByIdWithClientAsync(id);
        if (contract is null) return NotFound();

        /* Client role -> only their own contracts */
        if (CallerRole() == "Client" && contract.ClientId != CallerClientId())
            return Forbid();

        return Ok(contract);
    }

    // GET /api/contracts/{id}/download -> stream the attached PDF -> 200 OK (file) | 403 Forbidden | 404 Not Found
    [HttpGet("{id:int}/download")]
    [Authorize(Policy = "Assigned")]
    public async Task<IActionResult> Download(int id)
    {
        var contract = await _contracts.GetByIdAsync(id);

        if (contract is null
            || string.IsNullOrEmpty(contract.StoredFileName)
            || string.IsNullOrEmpty(contract.OriginalFileName))
            return NotFound();

        /* Client role -> only their own contract files */
        if (CallerRole() == "Client" && contract.ClientId != CallerClientId())
            return Forbid();

        var file = await _fileStorage.LoadAsync(contract.StoredFileName, contract.OriginalFileName);
        if (file is null) return NotFound();

        // FileContentResult streams bytes to the browser (adegeo, n.d.)
        // -> "application/pdf" tells the browser to treat it as a PDF
        // -> OriginalFileName is what appears in the browsers download
        return File(file.Content, file.ContentType, file.OriginalFileName);
    }

    // POST /api/contracts -> create a new contract -> 201 Created | 400 Bad Request
    [HttpPost]
    [Authorize(Policy = "ManagerOrAbove")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Create([FromForm] ContractDto dto, IFormFile? file)
    {
        if (!ModelState.IsValid) // validates the model based on data annotations e.g. [Required] etc. (tdykstra, 2025b)
            return BadRequest(ModelState);

        // build Contract entity from form data —> file handled separately
        var contract = new Contract
        {
            Name = dto.Name,
            ClientId = dto.ClientId,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            ServiceLevel = dto.ServiceLevel,
            Status = dto.Status
        };

        var result = await _contracts.AddAsync(contract, file);
        if (!result.IsValid)
            return BadRequest(new { error = result.ErrorMessage });

        return CreatedAtAction(nameof(GetById), new { id = contract.Id }, contract);
    }

    // PUT /api/contracts/{id} -> update an existing contract -> 204 No Content | 400 Bad Request | 404 Not Found
    [HttpPut("{id:int}")]
    [Authorize(Policy = "ManagerOrAbove")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Update(int id, [FromForm] ContractDto dto, IFormFile? file)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        // load existing contract to get current file info and handle file immutability on update
        var existing = await _contracts.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var contract = new Contract
        {
            Id = id,
            Name = dto.Name,
            ClientId = dto.ClientId,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            ServiceLevel = dto.ServiceLevel,
            Status = dto.Status
        };

        // -> file is null when no new file was uploaded
        // -> file has a value when contract had no file and user uploads one
        // -> existing file is immutable once set (service enforces this)
        var result = await _contracts.UpdateAsync(contract, file);
        if (!result.IsValid)
            return BadRequest(new { error = result.ErrorMessage });

        return NoContent();
    }

    // PATCH /api/contracts/{id}/status -> dedicated status update action for quick transitions -> 204 No Content | 400 Bad Request | 404 Not Found
    [HttpPatch("{id:int}/status")]
    [Authorize(Policy = "ManagerOrAbove")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateContractStatusDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _contracts.UpdateStatusAsync(id, dto.Status);
        if (!result.IsValid)
            return NotFound();

        return NoContent();
    }

    // DELETE /api/contracts/{id} -> confirmed deletion -> 204 No Content | 409 Conflict (has service requests)
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "ManagerOrAbove")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _contracts.DeleteAsync(id);
        if (!result.IsValid)
            return Conflict(new { error = result.ErrorMessage });
        return NoContent();
    }
}
