using GLMS.Web.Services;
using GLMS.Web.Models.Enums;
using GLMS.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GLMS.Web.Controllers;

/*
ServiceRequestsController:
-> Handles HTTP requests for Service Request actions
-> Delegates to IApiServiceRequestService — CoR and Strategy execute server-side in GLMS.API (Oussama Belhadi, 2025)
*/

[Authorize]
public class ServiceRequestsController(
    IServiceRequestService serviceRequests,
    IContractService contracts) : Controller
{
    private readonly IServiceRequestService _serviceRequests = serviceRequests;
    private readonly IContractService _contracts = contracts; // injected to populate Contract dropdown on Create form (Oussama Belhadi, 2025)

    // Supported currencies are fixed by the Strategy implementations in GLMS.API
    private static readonly List<string> _supportedCurrencies = ["AED", "CNY", "EUR", "GBP", "USD"];

    // GET /ServiceRequests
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
    public async Task<IActionResult> Download(int id)
    {
        var result = await _serviceRequests.DownloadAsync(id);
        if (result is null) return NotFound();

        // FileContentResult streams bytes to the browser (adegeo, n.d.)
        return File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
    }

    // GET /ServiceRequests/Create?contractId=5
    [Authorize(Roles = "Admin,Manager,Sales")]
    public async Task<IActionResult> Create(int? contractId)
    {
        var vm = new CreateServiceRequestViewModel();

        if (contractId.HasValue)
            vm.ContractId = contractId.Value;

        await PopulateCreateDropdowns(vm);
        return View(vm);
    }

    // POST /ServiceRequests/Create
    [HttpPost]
    [Authorize(Roles = "Admin,Manager,Sales")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateServiceRequestViewModel vm)
    {
        ModelState.Remove(nameof(vm.AttachedFile));

        if (!ModelState.IsValid)
        {
            await PopulateCreateDropdowns(vm);
            return View(vm);
        }

        var result = await _serviceRequests.CreateAsync(
            vm.ContractId!.Value,
            vm.Description,
            vm.CostAmount,
            vm.Currency,
            vm.AttachedFile);

        if (!result.IsValid)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);
            await PopulateCreateDropdowns(vm);
            return View(vm);
        }

        return RedirectToAction(nameof(Index));
    }

    // GET /ServiceRequests/Edit/5
    [Authorize(Roles = "Admin,Manager,Sales")]
    public async Task<IActionResult> Edit(int id)
    {
        var sr = await _serviceRequests.GetByIdAsync(id);
        if (sr is null) return NotFound();

        var vm = new EditServiceRequestViewModel
        {
            Id = sr.Id,
            ContractId = sr.ContractId,
            Description = sr.Description,
            Status = sr.Status,
            ContractName = sr.Contract?.Name ?? $"Contract #{sr.ContractId}",
            CostOriginal = sr.CostOriginal,
            OriginalCurrency = sr.OriginalCurrency,
            CostZar = sr.CostZar,
            ExchangeRate = sr.ExchangeRate,
            StoredFileName = sr.StoredFileName,
            OriginalFileName = sr.OriginalFileName
        };

        PopulateEditDropdowns(vm);
        return View(vm);
    }

    // POST /ServiceRequests/Edit/5
    [HttpPost]
    [Authorize(Roles = "Admin,Manager,Sales")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditServiceRequestViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        ModelState.Remove(nameof(vm.AttachedFile));

        if (!ModelState.IsValid)
        {
            var current = await _serviceRequests.GetByIdAsync(id);
            if (current != null)
            {
                vm.ContractName = current.Contract?.Name ?? $"Contract #{current.ContractId}";
                vm.CostOriginal = current.CostOriginal;
                vm.OriginalCurrency = current.OriginalCurrency;
                vm.CostZar = current.CostZar;
                vm.ExchangeRate = current.ExchangeRate;
                vm.StoredFileName = current.StoredFileName;
                vm.OriginalFileName = current.OriginalFileName;
            }

            PopulateEditDropdowns(vm);
            return View(vm);
        }

        var existing = await _serviceRequests.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var result = await _serviceRequests.UpdateAsync(id, vm.Description, vm.Status, vm.AttachedFile);

        if (!result.IsValid)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);

            vm.ContractName = existing.Contract?.Name ?? $"Contract #{existing.ContractId}";
            vm.CostOriginal = existing.CostOriginal;
            vm.OriginalCurrency = existing.OriginalCurrency;
            vm.CostZar = existing.CostZar;
            vm.ExchangeRate = existing.ExchangeRate;
            vm.StoredFileName = existing.StoredFileName;
            vm.OriginalFileName = existing.OriginalFileName;

            PopulateEditDropdowns(vm);
            return View(vm);
        }

        return RedirectToAction(nameof(Index));
    }

    // GET /ServiceRequests/Delete/5
    [Authorize(Roles = "Admin,Manager,Sales")]
    public async Task<IActionResult> Delete(int id)
    {
        var request = await _serviceRequests.GetByIdAsync(id);
        if (request is null) return NotFound();
        return View(request);
    }

    // POST /ServiceRequests/Delete/5
    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = "Admin,Manager,Sales")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _serviceRequests.DeleteAsync(id);
        if (!result.IsValid)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);

            var request = await _serviceRequests.GetByIdAsync(id);
            if (request is null) return NotFound();
            return View(request);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateCreateDropdowns(CreateServiceRequestViewModel vm)
    {
        var allContracts = await _contracts.GetAllAsync();

        vm.ContractOptions = [.. allContracts.Select(c => new SelectListItem($"{c.Name} ({c.Status})", c.Id.ToString()))];

        vm.CurrencyOptions = _supportedCurrencies
            .Select(code => new SelectListItem(code, code))
            .ToList();
    }

    private static void PopulateEditDropdowns(EditServiceRequestViewModel vm)
    {
        vm.StatusOptions = Enum.GetValues<ServiceRequestStatus>()
            .Select(s => new SelectListItem(s.ToString(), s.ToString()))
            .ToList();
    }
}
