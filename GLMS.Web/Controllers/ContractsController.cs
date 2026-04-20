using GLMS.Web.Models;
using GLMS.Web.Models.Enums;
using GLMS.Web.Services;
using GLMS.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GLMS.Web.Controllers;

// ContractsController.cs
// -> Handles all HTTP routing for /Contracts
// -> Thin controller: delegates to IContractService for all business logic
// -> IFileStorageService injected here only for Download 
//    —> building the HTTP file response is a controller concern, not a service concern

public class ContractsController(
    IContractService contracts,
    IClientService clients,
    IFileStorageService fileStorage) : Controller
{
    private readonly IContractService _contracts = contracts;
    private readonly IClientService _clients = clients;
    private readonly IFileStorageService _fileStorage = fileStorage;

    // GET /Contracts
    public async Task<IActionResult> Index()
    {
        var contracts = await _contracts.GetAllAsync();
        return View(contracts);
    }

    // GET /Contracts/Details/5
    // -> Uses GetByIdWithClientAsync so Client.Name is available in the view
    public async Task<IActionResult> Details(int id)
    {
        var contract = await _contracts.GetByIdWithClientAsync(id);
        if (contract is null) return NotFound();
        return View(contract);
    }

    // GET /Contracts/Create
    public async Task<IActionResult> Create()
    {
        var vm = new ContractFormViewModel();
        await PopulateDropdowns(vm);
        return View(vm);
    }

    // POST /Contracts/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ContractFormViewModel vm)
    {
        // Remove file from ModelState validation —> it is optional
        ModelState.Remove(nameof(vm.File));

        if (!ModelState.IsValid)
        {
            await PopulateDropdowns(vm);
            return View(vm);
        }

        var contract = new Contract
        {
            Name = vm.Name,
            ClientId = vm.ClientId,
            StartDate = vm.StartDate,
            EndDate = vm.EndDate,
            ServiceLevel = vm.ServiceLevel,
            Status = vm.Status
        };

        // -> AddAsync handles file save internally if a file is provided
        await _contracts.AddAsync(contract, vm.File);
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
    // -> Passes vm.File to UpdateAsync
    // -> Service enforces immutability: file only saved if none currently exists
    // -> StoredFileName and OriginalFileName preserved via hidden fields when no upload occurs
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ContractFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        ModelState.Remove(nameof(vm.File));

        if (!ModelState.IsValid)
        {
            await PopulateDropdowns(vm);
            return View(vm);
        }

        var contract = new Contract
        {
            Id = vm.Id,
            Name = vm.Name,
            ClientId = vm.ClientId,
            StartDate = vm.StartDate,
            EndDate = vm.EndDate,
            ServiceLevel = vm.ServiceLevel,
            Status = vm.Status,
            StoredFileName = vm.StoredFileName,
            OriginalFileName = vm.OriginalFileName
        };

        // -> vm.File is null when no file was uploaded (existing file shown as read-only)
        // -> vm.File has a value when contract had no file and user uploaded one
        await _contracts.UpdateAsync(contract, vm.File);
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
    // -> ContractService.DeleteAsync also removes the PDF from disk
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _contracts.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }

    // GET /Contracts/Download/5
    // -> Reads the stored UUID file from disk and returns it with the original filename
    // -> Browser receives the file as a download with the user's original name restored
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

        // -> FileContentResult streams bytes to the browser
        // -> "application/pdf" tells the browser to treat it as a PDF
        // -> OriginalFileName is what appears in the browser's Save As dialog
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
        vm.Results = await _contracts.SearchAsync(vm.Status, vm.From, vm.To);
        PopulateSearchDropdowns(vm);
        return View(vm);
    }

    // Private helpers —> populate dropdown options before rendering any form view
    private async Task PopulateDropdowns(ContractFormViewModel vm)
    {
        var clients = await _clients.GetAllAsync();

        vm.ClientOptions = clients
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
            .ToList();

        vm.ServiceLevelOptions = Enum.GetValues<ServiceLevel>()
            .Select(sl => new SelectListItem(sl.ToString(), sl.ToString()))
            .ToList();

        vm.StatusOptions = Enum.GetValues<ContractStatus>()
            .Select(s => new SelectListItem(s.ToString(), s.ToString()))
            .ToList();
    }

    private void PopulateSearchDropdowns(ContractSearchViewModel vm)
    {
        // -> Add a blank option so "any status" is the default
        vm.StatusOptions = new List<SelectListItem>
        {
            new SelectListItem("— Any Status —", "")
        };

        vm.StatusOptions.AddRange(
            Enum.GetValues<ContractStatus>()
                .Select(s => new SelectListItem(s.ToString(), s.ToString())));
    }

}