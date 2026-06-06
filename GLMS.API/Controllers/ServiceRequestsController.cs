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

    // GET /api/servicerequests -> list all service requests -> 200 OK
    [HttpGet]
    [Authorize(Policy = "Assigned")]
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

    // GET /api/servicerequests/{id} -> single service request -> 200 OK | 403 Forbidden | 404 Not Found
    [HttpGet("{id:int}")]
    [Authorize(Policy = "Assigned")]
    public async Task<IActionResult> GetById(int id)
    {
        var request = await _serviceRequests.GetByIdAsync(id);
        if (request is null) return NotFound();

        /* Client role -> only requests on their own contracts */
        if (CallerRole() == "Client" && request.Contract?.ClientId != CallerClientId())
            return Forbid();

        return Ok(request);
    }

    // GET /api/servicerequests/bycontract/{contractId} -> all service requests for a contract -> 200 OK | 403 Forbidden
    [HttpGet("bycontract/{contractId:int}")]
    [Authorize(Policy = "Assigned")]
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

    // GET /api/servicerequests/{id}/download -> stream the attached PDF -> 200 OK (file) | 403 Forbidden | 404 Not Found
    [HttpGet("{id:int}/download")]
    [Authorize(Policy = "Assigned")]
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

    // POST /api/servicerequests -> create a new service request, runs CoR + currency strategy pipeline -> 201 Created | 400 Bad Request
    [HttpPost]
    [Authorize(Policy = "SalesOrAbove")]
    [Consumes("multipart/form-data")]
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

    // PUT /api/servicerequests/{id} -> update description, status, and optionally replace file -> 204 No Content | 400 Bad Request | 404 Not Found
    [HttpPut("{id:int}")]
    [Authorize(Policy = "SalesOrAbove")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Update(int id, [FromForm] UpdateServiceRequestDto dto, IFormFile? file)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var existing = await _serviceRequests.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var result = await _serviceRequests.UpdateAsync(id, dto.Description, dto.Status, file);

        if (!result.IsValid)
            return BadRequest(new { error = result.ErrorMessage });

        return NoContent();
    }

    // DELETE /api/servicerequests/{id} -> confirmed deletion -> 204 No Content | 409 Conflict (status not Pending)
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "SalesOrAbove")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _serviceRequests.DeleteAsync(id);
        if (!result.IsValid)
            return Conflict(new { error = result.ErrorMessage });
        return NoContent();
    }
}
