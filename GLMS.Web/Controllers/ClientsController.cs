using GLMS.Web.Services;
using GLMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GLMS.Web.Controllers;

/*
ClientsController:
-> Handles HTTP requests for Client actions
-> Delegates to IApiClientService which calls GLMS.API — no database access in this layer (Oussama Belhadi, 2025)
*/

[Authorize(Roles = "Admin,Manager,Sales")]
public class ClientsController(IClientService clients, IContractService contracts) : Controller
{
    private readonly IClientService _clients = clients;
    private readonly IContractService _contracts = contracts;

    // GET /Clients —> list all clients
    public async Task<IActionResult> Index()
    {
        var allClients = await _clients.GetAllAsync();
        var allContracts = await _contracts.GetAllAsync();

        ViewBag.ContractCounts = allContracts
            .GroupBy(c => c.ClientId)
            .ToDictionary(g => g.Key, g => g.Count());

        return View(allClients);
    }

    // GET /Clients/Details/5 -> show details for a specific client
    public async Task<IActionResult> Details(int id)
    {
        var client = await _clients.GetByIdWithContractsAsync(id);
        if (client is null) return NotFound();
        return View(client);
    }

    // GET /Clients/Create —> renders empty create form
    [Authorize(Roles = "Admin,Manager")]
    public IActionResult Create() => View();

    // POST /Clients/Create —> submit create form data
    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    [ValidateAntiForgeryToken] // prevents cross-site request forgery (CSRF) (tdykstra, 2025c)
    public async Task<IActionResult> Create(Client client)
    {
        if (!ModelState.IsValid) return View(client); // validates the model based on data annotations e.g. [Required] etc. (tdykstra, 2025b)

        var error = await _clients.AddAsync(client);
        if (error != null)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(client);
        }

        return RedirectToAction(nameof(Index));
    }

    // GET /Clients/Edit/5 —> shows edit form with existing client data
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Edit(int id)
    {
        var client = await _clients.GetByIdAsync(id);
        if (client is null) return NotFound();
        return View(client);
    }

    // POST /Clients/Edit/5 —> submit edit form data
    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Client client)
    {
        if (id != client.Id) return BadRequest();
        if (!ModelState.IsValid) return View(client);

        var error = await _clients.UpdateAsync(id, client);
        if (error != null)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(client);
        }

        return RedirectToAction(nameof(Index));
    }

    // GET /Clients/Delete/5 —> delete confirmation page
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Delete(int id)
    {
        var client = await _clients.GetByIdAsync(id);
        if (client is null) return NotFound();
        return View(client);
    }

    // POST /Clients/Delete/5 —> confirmed deletion
    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = "Admin,Manager")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _clients.DeleteAsync(id);
        if (!result.IsValid)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);

            var client = await _clients.GetByIdAsync(id);
            if (client is null) return NotFound();
            return View(client);
        }

        return RedirectToAction(nameof(Index));
    }
}
