using GLMS.Web.DTOs;
using GLMS.Web.Models.Enums;
using GLMS.Web.Services;
using GLMS.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GLMS.Web.Controllers;

// ServiceRequestsController.cs
// -> Handles all HTTP routing for /ServiceRequests
// -> Create POST: maps ViewModel -> ServiceRequestDto -> calls full CoR + Strategy pipeline
// -> ValidationResult from CreateAsync drives success redirect vs error re-render
// -> No Edit action — service requests are immutable after creation (audit trail)

public class ServiceRequestsController(
    IServiceRequestService serviceRequests,
    IContractService contracts,
    IFileStorageService fileStorage) : Controller
{
    private readonly IServiceRequestService _serviceRequests = serviceRequests;
    private readonly IContractService _contracts = contracts;
    private readonly IFileStorageService _fileStorage = fileStorage;

    // GET /ServiceRequests
    // -> Shows all service requests across all contracts
    public async Task<IActionResult> Index()
    {
        var requests = await _serviceRequests.GetAllAsync();
        return View(requests);
    }

    // GET /ServiceRequests/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var request = await _serviceRequests.GetByIdAsync(id);
        if (request is null) return NotFound();
        return View(request);
    }

    // GET /ServiceRequests/Download/5
    // -> Reads file from disk using stored UUID filename
    // -> Returns it to the browser under the original filename
    public async Task<IActionResult> Download(int id)
    {
        var request = await _serviceRequests.GetByIdAsync(id);

        if (request is null) return NotFound();
        if (request.StoredFileName is null) return NotFound();

        var result = await _fileStorage.LoadAsync(request.StoredFileName, request.OriginalFileName!);

        if (result is null) return NotFound();

        return File(result.Content, result.ContentType, result.OriginalFileName);
    }

    // GET /ServiceRequests/Create?contractId=5
    // -> contractId optional — pre-selects the contract in the dropdown if provided
    public async Task<IActionResult> Create(int? contractId)
    {
        var vm = new CreateServiceRequestViewModel();

        if (contractId.HasValue)
            vm.ContractId = contractId.Value;

        await PopulateDropdowns(vm);
        return View(vm);
    }

    // POST /ServiceRequests/Create
    // -> Maps ViewModel to ServiceRequestDto
    // -> Calls CreateAsync which runs: CoR validation -> strategy selection -> rate fetch -> ZAR conversion -> persist
    // -> ValidationResult.IsValid false: re-render form with error message
    // -> ValidationResult.IsValid true: redirect to Index
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateServiceRequestViewModel vm)
    {
        // Remove file from ModelState — attachment is optional
        ModelState.Remove(nameof(vm.AttachedFile));

        if (!ModelState.IsValid)
        {
            await PopulateDropdowns(vm);
            return View(vm);
        }

        // Map ViewModel -> DTO before passing to service layer
        // -> Service never receives a ViewModel — keeps service layer decoupled from UI
        var dto = new ServiceRequestDto
        {
            ContractId = vm.ContractId,
            Description = vm.Description,
            CostAmount = vm.CostAmount,
            Currency = vm.Currency,
            AttachedFile = vm.AttachedFile
        };

        var result = await _serviceRequests.CreateAsync(dto);

        if (!result.IsValid)
        {
            // -> Surface the CoR chain error message directly in the form
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Validation failed.");
            await PopulateDropdowns(vm);
            return View(vm);
        }

        return RedirectToAction(nameof(Index));
    }

    // GET /ServiceRequests/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var request = await _serviceRequests.GetByIdAsync(id);
        if (request is null) return NotFound();
        return View(request);
    }

    // POST /ServiceRequests/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _serviceRequests.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateDropdowns(CreateServiceRequestViewModel vm)
    {
        var allContracts = await _contracts.GetAllAsync();

        // -> Show all contracts with status label so the CoR rejection can be triggered in testing
        vm.ContractOptions = allContracts
            .Select(c => new SelectListItem($"{c.Name} ({c.Status})", c.Id.ToString()))
            .ToList();

        vm.CurrencyOptions =
        [
            new SelectListItem("USD — US Dollar", "USD"),
        new SelectListItem("EUR — Euro",      "EUR")
        ];
    }
}