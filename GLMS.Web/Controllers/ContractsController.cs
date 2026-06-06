using GLMS.Web.Services;
using GLMS.Web.Models;
using GLMS.Web.Models.Enums;
using GLMS.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GLMS.Web.Controllers;

/*
ContractsController:
-> Handles HTTP requests for Contract actions
-> Delegates to IApiContractService — no database or file system access in this layer (Oussama Belhadi, 2025)
*/

[Authorize]
public class ContractsController(
    IContractService contracts,
    IClientService clients,
    IServiceRequestService serviceRequests) : Controller
{
    private readonly IContractService _contracts = contracts;
    private readonly IClientService _clients = clients; // injected to populate Client dropdowns on Create/Edit forms (Oussama Belhadi, 2025)
    private readonly IServiceRequestService _serviceRequests = serviceRequests;

    // GET /Contracts
    public async Task<IActionResult> Index()
    {
        var allContracts = await _contracts.GetAllAsync();
        var allRequests = await _serviceRequests.GetAllAsync();

        ViewBag.ServiceRequestCounts = allRequests
            .GroupBy(sr => sr.ContractId)
            .ToDictionary(g => g.Key, g => g.Count());

        return View(allContracts);
    }

    // GET /Contracts/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var contract = await _contracts.GetByIdWithClientAsync(id);
        if (contract is null) return NotFound();
        return View(contract);
    }

    // GET /Contracts/Create
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Create()
    {
        var vm = new ContractFormViewModel();
        await PopulateDropdowns(vm);
        return View(vm);
    }

    // POST /Contracts/Create
    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ContractFormViewModel vm)
    {
        ModelState.Remove(nameof(vm.File));

        if (!ModelState.IsValid)
        {
            await PopulateDropdowns(vm);
            return View(vm);
        }

        // build Contract entity from form data —> file handled separately
        var contract = new Contract
        {
            Name = vm.Name,
            ClientId = vm.ClientId!.Value,
            StartDate = vm.StartDate,
            EndDate = vm.EndDate,
            ServiceLevel = vm.ServiceLevel,
            Status = vm.Status
        };

        var result = await _contracts.AddAsync(contract, vm.File);
        if (!result.IsValid)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);
            await PopulateDropdowns(vm);
            return View(vm);
        }

        return RedirectToAction(nameof(Index));
    }

    // GET /Contracts/Edit/5
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Edit(int id)
    {
        var contract = await _contracts.GetByIdAsync(id);
        if (contract is null) return NotFound();

        var vm = new ContractFormViewModel
        {
            Id = contract.Id,
            Name = contract.Name,
            ClientId = contract.ClientId,
            StartDate = contract.StartDate,
            EndDate = contract.EndDate,
            ServiceLevel = contract.ServiceLevel,
            Status = contract.Status,
            StoredFileName = contract.StoredFileName,
            OriginalFileName = contract.OriginalFileName
        };

        await PopulateDropdowns(vm);
        return View(vm);
    }

    // POST /Contracts/Edit/5
    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ContractFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        ModelState.Remove(nameof(vm.File));

        if (!ModelState.IsValid)
        {
            var current = await _contracts.GetByIdAsync(id);
            if (current != null)
            {
                vm.StoredFileName = current.StoredFileName;
                vm.OriginalFileName = current.OriginalFileName;
            }

            await PopulateDropdowns(vm);
            return View(vm);
        }

        var existing = await _contracts.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var contract = new Contract
        {
            Id = vm.Id,
            Name = vm.Name,
            ClientId = vm.ClientId!.Value,
            StartDate = vm.StartDate,
            EndDate = vm.EndDate,
            ServiceLevel = vm.ServiceLevel,
            Status = vm.Status
        };

        // -> vm.File is null when no file was uploaded
        // -> vm.File has a value when contract had no file and user uploaded one
        // -> existing file shown as read only on form
        var result = await _contracts.UpdateAsync(contract, vm.File);
        if (!result.IsValid)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);

            vm.StoredFileName = existing.StoredFileName;
            vm.OriginalFileName = existing.OriginalFileName;

            await PopulateDropdowns(vm);
            return View(vm);
        }

        return RedirectToAction(nameof(Index));
    }

    // GET /Contracts/Delete/5
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Delete(int id)
    {
        var contract = await _contracts.GetByIdWithClientAsync(id);
        if (contract is null) return NotFound();
        return View(contract);
    }

    // POST /Contracts/Delete/5
    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = "Admin,Manager")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _contracts.DeleteAsync(id);
        if (!result.IsValid)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);

            var contract = await _contracts.GetByIdWithClientAsync(id);
            if (contract is null) return NotFound();
            return View(contract);
        }

        return RedirectToAction(nameof(Index));
    }

    // GET /Contracts/Download/5
    public async Task<IActionResult> Download(int id)
    {
        var result = await _contracts.DownloadAsync(id);
        if (result is null) return NotFound();

        // FileContentResult streams bytes to the browser (adegeo, n.d.)
        return File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
    }

    // GET /Contracts/Search
    public IActionResult Search()
    {
        var vm = new ContractSearchViewModel();
        PopulateSearchDropdowns(vm);
        return View(vm);
    }

    // POST /Contracts/Search
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Search(ContractSearchViewModel vm)
    {
        var searchValidation = ValidateSearchRange(vm.From, vm.To);
        if (!searchValidation.IsValid)
        {
            ModelState.AddModelError(string.Empty, searchValidation.ErrorMessage);
            vm.Results = null;

            PopulateSearchDropdowns(vm);
            return View(vm);
        }

        vm.Results = await _contracts.SearchAsync(vm.Status, vm.From, vm.To);

        PopulateSearchDropdowns(vm);
        return View(vm);
    }

    // POST /Contracts/UpdateStatus/5 -> dedicated status update action for quick actions on Index
    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, ContractStatus status, string? returnUrl = null)
    {
        await _contracts.UpdateStatusAsync(id, status);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }

    // Helpers to populate dropdown options before rendering any form view (Saini, 2021)

    private async Task PopulateDropdowns(ContractFormViewModel vm)
    {
        var allClients = await _clients.GetAllAsync();

        vm.ClientOptions = [.. allClients.Select(c => new SelectListItem(c.Name, c.Id.ToString()))];

        vm.ServiceLevelOptions = [.. Enum.GetValues<ServiceLevel>().Select(sl => new SelectListItem(sl.ToString(), sl.ToString()))];

        vm.StatusOptions = [.. Enum.GetValues<ContractStatus>().Select(s => new SelectListItem(s.ToString(), s.ToString()))];
    }

    private static void PopulateSearchDropdowns(ContractSearchViewModel vm)
    {
        vm.StatusOptions = new List<SelectListItem>
        {
            new SelectListItem("— Any Status —", "")
        };

        vm.StatusOptions.AddRange(
            Enum.GetValues<ContractStatus>()
                .Select(s => new SelectListItem(s.ToString(), s.ToString())));
    }

    /* Pure date-range guard — no API call needed */
    private static (bool IsValid, string ErrorMessage) ValidateSearchRange(DateTime? from, DateTime? to)
    {
        if (from.HasValue && to.HasValue && from > to)
            return (false, "'From' date must be before 'To' date.");
        return (true, string.Empty);
    }
}
