using System.Security.Claims;
using GLMS.API.DTOs;
using GLMS.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GLMS.API.Controllers;

/*
ServiceRequestsController (API):
-> Handles HTTP requests for Service Request actions (JeremyLikness, 2026)
-> Uses FileStorageService to serve file downloads
-> Client-role callers receive only service requests scoped to their ClientId (Plan.md §Role system)
*/

[ApiController]
[Route("api/servicerequests")]
[Produces("application/json")]
public class ServiceRequestsController(
    IServiceRequestService serviceRequests,
    IContractService contracts,
    IFileStorageService fileStorage) : ControllerBase
{
    private readonly IServiceRequestService _serviceRequests = serviceRequests;
    private readonly IContractService _contracts = contracts; // used for contract-ownership checks on Client-role requests
    private readonly IFileStorageService _fileStorage = fileStorage; // injected to build file responses for Download action (Oussama Belhadi, 2025)

    /* Reads the caller's role from the JWT Role claim */
    private string? CallerRole() => User.FindFirstValue(ClaimTypes.Role);

    /* Reads the caller's linked ClientId from the custom "clientId" JWT claim -> present only when Role == Client */
    private int? CallerClientId()
    {
        var raw = User.FindFirstValue("clientId");
        return int.TryParse(raw, out var id) ? id : null;
    }

    /// <summary>Retrieve all service requests. Client-role callers receive only requests on their own contracts.</summary>
    /// <returns>Array of service request records.</returns>
    [HttpGet]
    [Authorize(Policy = "Assigned")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll()
    {
        /* Client role -> only their own service requests */
        if (CallerRole() == "Client")
        {
            var clientId = CallerClientId();
            if (clientId is null) return Forbid();
            return Ok(await _serviceRequests.GetByClientIdAsync(clientId.Value));
        }

        return Ok(await _serviceRequests.GetAllAsync());
    }

    /// <summary>Retrieve a single service request by ID. Client-role callers receive 403 for requests not on their contracts.</summary>
    /// <param name="id">The service request identifier.</param>
    /// <returns>The service request record, or 404 if not found.</returns>
    [HttpGet("{id:int}")]
    [Authorize(Policy = "Assigned")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var request = await _serviceRequests.GetByIdAsync(id);
        if (request is null) return NotFound();

        /* Client role -> only requests on their own contracts */
        if (CallerRole() == "Client" && request.Contract?.ClientId != CallerClientId())
            return Forbid();

        return Ok(request);
    }

    /// <summary>Retrieve all service requests for a specific contract. Client-role callers receive 403 if the contract is not theirs.</summary>
    /// <param name="contractId">The contract identifier.</param>
    /// <returns>Array of service requests for the given contract.</returns>
    [HttpGet("bycontract/{contractId:int}")]
    [Authorize(Policy = "Assigned")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetByContract(int contractId)
    {
        /* Client role -> verify the contract belongs to them before returning its requests */
        if (CallerRole() == "Client")
        {
            var clientId = CallerClientId();
            if (clientId is null) return Forbid();

            var contract = await _contracts.GetByIdAsync(contractId);
            if (contract is null || contract.ClientId != clientId)
                return Forbid();
        }

        return Ok(await _serviceRequests.GetByContractIdAsync(contractId));
    }

    /// <summary>Download the file attached to a service request. Client-role callers can only download files on their own contracts.</summary>
    /// <param name="id">The service request identifier.</param>
    /// <returns>The file as a binary stream, or 404 if no file is attached.</returns>
    [HttpGet("{id:int}/download")]
    [Authorize(Policy = "Assigned")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(int id)
    {
        var request = await _serviceRequests.GetByIdAsync(id);

        if (request is null) return NotFound();
        if (request.StoredFileName is null) return NotFound();

        /* Client role -> only files on their own contracts */
        if (CallerRole() == "Client" && request.Contract?.ClientId != CallerClientId())
            return Forbid();

        var result = await _fileStorage.LoadAsync(request.StoredFileName, request.OriginalFileName!);
        if (result is null) return NotFound();

        // FileContentResult streams bytes to the browser (adegeo, n.d.)
        // -> "application/pdf" tells the browser to treat it as a PDF
        // -> OriginalFileName is what appears in the browsers download
        return File(result.Content, result.ContentType, result.OriginalFileName);
    }

    /// <summary>
    /// Create a new service request. Runs the Chain of Responsibility pipeline (contract status → file type → cost) and applies
    /// the currency conversion Strategy before saving. The contract must be Active and only PDF files are accepted.
    /// </summary>
    /// <param name="dto">Contract ID, description, cost amount, currency code (USD/EUR/GBP/CNY/AED), and optional PDF attachment.</param>
    /// <returns>The created service request, or 400 with an error message if validation fails.</returns>
    [HttpPost]
    [Authorize(Policy = "SalesOrAbove")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromForm] ServiceRequestDto dto)
    {
        if (!ModelState.IsValid) // validates the model based on data annotations e.g. [Required] etc. (tdykstra, 2025b)
            return BadRequest(ModelState);

        var result = await _serviceRequests.CreateAsync(dto);

        if (!result.IsValid)
            return BadRequest(new { error = result.ErrorMessage });

        /* CreateAsync does not return the entity — reload the latest SR for this contract */
        var created = (await _serviceRequests.GetByContractIdAsync(dto.ContractId)).FirstOrDefault();
        return created is null
            ? Ok(new { message = "Created" })
            : CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Update the description, status, and optionally the attached file of a service request.</summary>
    /// <param name="id">The service request identifier.</param>
    /// <param name="dto">Updated description and status.</param>
    /// <param name="AttachedFile">Optional replacement file attachment.</param>
    [HttpPut("{id:int}")]
    [Authorize(Policy = "SalesOrAbove")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, [FromForm] UpdateServiceRequestDto dto, IFormFile? AttachedFile)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var existing = await _serviceRequests.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var result = await _serviceRequests.UpdateAsync(id, dto.Description, dto.Status, AttachedFile);

        if (!result.IsValid)
            return BadRequest(new { error = result.ErrorMessage });

        return NoContent();
    }

    /// <summary>Delete a service request and its attached file. Only Pending requests can be deleted — fails with 409 for any other status.</summary>
    /// <param name="id">The service request identifier.</param>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "SalesOrAbove")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var existing = await _serviceRequests.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var result = await _serviceRequests.DeleteAsync(id);
        if (!result.IsValid)
            return Conflict(new { error = result.ErrorMessage });
        return NoContent();
    }
}
