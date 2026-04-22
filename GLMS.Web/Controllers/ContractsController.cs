using GLMS.Web.Models;
using GLMS.Web.Models.Enums;
using GLMS.Web.DTOs;
using GLMS.Web.Services;
using GLMS.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GLMS.Web.Controllers;

/*
ContractsController:
-> Handles HTTP requests for Contract actions
-> Uses ClientService to populate dropdowns
-> Uses FileStorageService to serve file downloads
*/

[Authorize]
public class ContractsController(
    IContractService contracts,
    IClientService clients,
    IServiceRequestService serviceRequests,
    IFileStorageService fileStorage) : Controller
{
    private readonly IContractService _contracts = contracts;
    private readonly IClientService _clients = clients; // injected to populate Client dropdowns on Create/Edit forms (Oussama Belhadi, 2025)
    private readonly IServiceRequestService _serviceRequests = serviceRequests;
    private readonly IFileStorageService _fileStorage = fileStorage; // injected to build file responses for Download action (Oussama Belhadi, 2025)

    // GET /Contracts
    public async Task<IActionResult> Index()
    {
        var contracts = await _contracts.GetAllAsync();
        var serviceRequests = await _serviceRequests.GetAllAsync();

        ViewBag.ServiceRequestCounts = serviceRequests
            .GroupBy(sr => sr.ContractId)
            .ToDictionary(g => g.Key, g => g.Count());

        return View(contracts);
    }

    // GET /Contracts/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var contract = await _contracts.GetByIdWithClientAsync(id); // include Client for details view
        if (contract is null) return NotFound();
        return View(contract);
    }

    // GET /Contracts/Create
    public async Task<IActionResult> Create()
    {
        var vm = new ContractFormViewModel();
        await PopulateDropdowns(vm); // populate dropdowns before rendering the form
        return View(vm);
    }

    // POST /Contracts/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ContractFormViewModel vm)
    {
        ModelState.Remove(nameof(vm.File)); // remove file from model state -> optional

        if (!ModelState.IsValid)
        {
            await PopulateDropdowns(vm);
            return View(vm);
        }

        // build Contract entity from form data —> file handled separately
        var contract = new Contract
        {
            Name = vm.Name,
            ClientId = vm.ClientId,
            StartDate = vm.StartDate,
            EndDate = vm.EndDate,
            ServiceLevel = vm.ServiceLevel,
            Status = vm.Status
        };

        var result = await _contracts.AddAsync(contract, vm.File); // pass uploaded file to service

        if (!result.IsValid)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);
            await PopulateDropdowns(vm);
            return View(vm);
        }

        return RedirectToAction(nameof(Index));
    }

    // GET /Contracts/Edit/5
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

        // load existing contract to get current file info and handle file immutability on update
        var existing = await _contracts.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var contract = new Contract
        {
            Id = vm.Id,
            Name = vm.Name,
            ClientId = vm.ClientId,
            StartDate = vm.StartDate,
            EndDate = vm.EndDate,
            ServiceLevel = vm.ServiceLevel,
            Status = vm.Status
        };

        // -> vm.File is null when no file was uploaded
        // -> vm.File has a value when contract had no file and user uploaded one
        // -> existing file shown as read only on form
        var updateResult = await _contracts.UpdateAsync(contract, vm.File);
        if (!updateResult.IsValid)
        {
            ModelState.AddModelError(string.Empty, updateResult.ErrorMessage);

            vm.StoredFileName = existing.StoredFileName;
            vm.OriginalFileName = existing.OriginalFileName;

            await PopulateDropdowns(vm);
            return View(vm);
        }

        return RedirectToAction(nameof(Index));
    }

    // GET /Contracts/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var contract = await _contracts.GetByIdWithClientAsync(id);
        if (contract is null) return NotFound();
        return View(contract);
    }

    // POST /Contracts/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _contracts.DeleteAsync(id);
        if (!result.IsValid)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);

            // Delete view binds against a Contract with its Client included
            var contract = await _contracts.GetByIdWithClientAsync(id);
            if (contract is null) return NotFound();
            return View(contract);
        }

        return RedirectToAction(nameof(Index));
    }

    // GET /Contracts/Download/5
    public async Task<IActionResult> Download(int id)
    {
        var contract = await _contracts.GetByIdAsync(id);

        if (contract is null
            || string.IsNullOrEmpty(contract.StoredFileName)
            || string.IsNullOrEmpty(contract.OriginalFileName))
            return NotFound();

        var result = await _fileStorage.LoadAsync(
            contract.StoredFileName,
            contract.OriginalFileName);

        if (result is null) return NotFound();

        // FileContentResult streams bytes to the browser (adegeo, n.d.)
        // -> "application/pdf" tells the browser to treat it as a PDF
        // -> OriginalFileName is what appears in the browsers download
        return File(result.Content, result.ContentType, result.OriginalFileName);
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
        var searchValidation = _contracts.ValidateSearchRange(vm.From, vm.To);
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
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, ContractStatus status, string? returnUrl = null)
    {
        var result = await _contracts.UpdateStatusAsync(id, status);
        if (!result.IsValid)
            return NotFound();

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }

    // Helpers to populate dropdown options before rendering any form view (Saini, 2021)

    private async Task PopulateDropdowns(ContractFormViewModel vm)
    {
        var clients = await _clients.GetAllAsync();

        vm.ClientOptions = [.. clients.Select(c => new SelectListItem(c.Name, c.Id.ToString()))];

        vm.ServiceLevelOptions = [.. Enum.GetValues<ServiceLevel>().Select(sl => new SelectListItem(sl.ToString(), sl.ToString()))];

        vm.StatusOptions = [.. Enum.GetValues<ContractStatus>().Select(s => new SelectListItem(s.ToString(), s.ToString()))];
    }

    private void PopulateSearchDropdowns(ContractSearchViewModel vm)
    {
        // Add a blank option so "any status" is the default
        vm.StatusOptions = new List<SelectListItem>
        {
            new SelectListItem("— Any Status —", "")
        };

        vm.StatusOptions.AddRange(
            Enum.GetValues<ContractStatus>()
                .Select(s => new SelectListItem(s.ToString(), s.ToString()))
                );
    }

}