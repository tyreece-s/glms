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
[Produces("application/json")]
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

    /// <summary>
    /// Retrieve contracts with optional filters. Client-role callers always receive only their own contracts regardless of any query parameters.
    /// </summary>
    /// <param name="status">Filter by status: Draft, Active, Expired, or Terminated.</param>
    /// <param name="from">Inclusive lower bound for the contract start date.</param>
    /// <param name="to">Inclusive upper bound for the contract end date.</param>
    /// <returns>Array of matching contract records.</returns>
    [HttpGet]
    [Authorize(Policy = "Assigned")]
    [ProducesResponseType(typeof(IEnumerable<Contract>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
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

    /// <summary>Retrieve a single contract by ID including its linked client. Client-role callers receive 403 for contracts not belonging to them.</summary>
    /// <param name="id">The contract identifier.</param>
    /// <returns>The contract with its associated client, or 404 if not found.</returns>
    [HttpGet("{id:int}")]
    [Authorize(Policy = "Assigned")]
    [ProducesResponseType(typeof(Contract), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var contract = await _contracts.GetByIdWithClientAsync(id);
        if (contract is null) return NotFound();

        /* Client role -> only their own contracts */
        if (CallerRole() == "Client" && contract.ClientId != CallerClientId())
            return Forbid();

        return Ok(contract);
    }

    /// <summary>Download the PDF attached to a contract. Client-role callers can only download files on their own contracts.</summary>
    /// <param name="id">The contract identifier.</param>
    /// <returns>The PDF as a binary stream, or 404 if no file is attached.</returns>
    [HttpGet("{id:int}/download")]
    [Authorize(Policy = "Assigned")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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

    /// <summary>Create a new contract. Optionally attach a PDF document via multipart form data.</summary>
    /// <param name="dto">Contract name, client ID, dates, service level, and initial status.</param>
    /// <param name="file">Optional PDF attachment (only PDF files are accepted).</param>
    /// <returns>The created contract with its assigned ID.</returns>
    [HttpPost]
    [Authorize(Policy = "ManagerOrAbove")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(Contract), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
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

    /// <summary>Update an existing contract. Uploading a new file replaces the attachment only if no file was previously stored — existing files are immutable.</summary>
    /// <param name="id">The contract identifier.</param>
    /// <param name="dto">Updated contract fields.</param>
    /// <param name="file">Optional PDF attachment (ignored if a file is already stored).</param>
    [HttpPut("{id:int}")]
    [Authorize(Policy = "ManagerOrAbove")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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

    /// <summary>Transition a contract to a new status using the State pattern.</summary>
    /// <param name="id">The contract identifier.</param>
    /// <param name="dto">The target status: Draft, Active, Expired, or Terminated.</param>
    [HttpPatch("{id:int}/status")]
    [Authorize(Policy = "ManagerOrAbove")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(int id, UpdateContractStatusDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var existing = await _contracts.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var result = await _contracts.UpdateStatusAsync(id, dto.Status);
        if (!result.IsValid)
            return BadRequest(new { error = result.ErrorMessage });

        return NoContent();
    }

    /// <summary>Delete a contract and its attached PDF from disk. Fails with 409 if the contract still has service requests — delete those first.</summary>
    /// <param name="id">The contract identifier.</param>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "ManagerOrAbove")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var existing = await _contracts.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var result = await _contracts.DeleteAsync(id);
        if (!result.IsValid)
            return Conflict(new { error = result.ErrorMessage });
        return NoContent();
    }
}
