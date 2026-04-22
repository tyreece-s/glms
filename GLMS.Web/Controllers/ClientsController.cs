using GLMS.Web.Models;
using GLMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GLMS.Web.Controllers;

/* 
Clients Controller
-> Handles HTTP requests for Client actions
-> Receives a request, calls the service, returns the view (Oussama Belhadi, 2025) 
*/

[Authorize]
public class ClientsController(IClientService clients, IContractService contracts) : Controller
{
    private readonly IClientService _clients = clients;
    private readonly IContractService _contracts = contracts;

    // GET /Clients —> list all clients
    public async Task<IActionResult> Index()
    {
        var clients = await _clients.GetAllAsync();
        var contracts = await _contracts.GetAllAsync();

        ViewBag.ContractCounts = contracts
            .GroupBy(c => c.ClientId)
            .ToDictionary(g => g.Key, g => g.Count());

        return View(clients);
    }

    // GET /Clients/Details/5 -> show details for a specific client
    public async Task<IActionResult> Details(int id)
    {
        var client = await _clients.GetByIdWithContractsAsync(id);
        if (client is null) return NotFound();
        return View(client);
    }

    // GET /Clients/Create —> renders empty create form
    public IActionResult Create() => View();

    // POST /Clients/Create —> submit create form data
    [HttpPost]
    [ValidateAntiForgeryToken] // prevents cross-site request forgery (CSRF) (tdykstra, 2025c)
    public async Task<IActionResult> Create(Client client)
    {
        if (!ModelState.IsValid) return View(client); // validates the model based on data annotations e.g. [Required] etc. (tdykstra, 2025b)

        await _clients.AddAsync(client);
        return RedirectToAction(nameof(Index));
    }

    // GET /Clients/Edit/5 —> shows edit form with existing client data
    public async Task<IActionResult> Edit(int id)
    {
        var client = await _clients.GetByIdAsync(id);
        if (client is null) return NotFound();
        return View(client);
    }

    // POST /Clients/Edit/5 —> submit edit form data
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Client client)
    {
        if (id != client.Id) return BadRequest(); // check route id matches client id from form data
        if (!ModelState.IsValid) return View(client);

        await _clients.UpdateAsync(client);
        return RedirectToAction(nameof(Index));
    }

    // GET /Clients/Delete/5 —> delete confirmation page
    public async Task<IActionResult> Delete(int id)
    {
        var client = await _clients.GetByIdAsync(id);
        if (client is null) return NotFound();
        return View(client);
    }

    // POST /Clients/Delete/5 —> confirmed deletion
    [HttpPost, ActionName("Delete")]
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