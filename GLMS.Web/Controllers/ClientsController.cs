using GLMS.Web.Models;
using GLMS.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace GLMS.Web.Controllers;

// ClientsController.cs
// -> Handles HTTP routing for the /Clients section
// -> receives request, calls service, returns view
// -> No DbContext access, no business logic — all delegated to IClientService

public class ClientsController(IClientService clients) : Controller
{
    private readonly IClientService _clients = clients;

    // GET /Clients — list all clients
    public async Task<IActionResult> Index()
    {
        var clients = await _clients.GetAllAsync();
        return View(clients);
    }

    // GET /Clients/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var client = await _clients.GetByIdAsync(id);
        if (client is null) return NotFound();
        return View(client);
    }

    // GET /Clients/Create — render empty form
    public IActionResult Create() => View();

    // POST /Clients/Create — submit form data
    // -> [ValidateAntiForgeryToken] prevents cross-site request forgery (CSRF)
    // -> ModelState.IsValid checks Data Annotations on Client model (e.g. [Required])
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Client client)
    {
        if (!ModelState.IsValid) return View(client);

        await _clients.AddAsync(client);
        return RedirectToAction(nameof(Index));
    }

    // GET /Clients/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var client = await _clients.GetByIdAsync(id);
        if (client is null) return NotFound();
        return View(client);
    }

    // POST /Clients/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Client client)
    {
        if (id != client.Id) return BadRequest();
        if (!ModelState.IsValid) return View(client);

        await _clients.UpdateAsync(client);
        return RedirectToAction(nameof(Index));
    }

    // GET /Clients/Delete/5 — confirmation page
    public async Task<IActionResult> Delete(int id)
    {
        var client = await _clients.GetByIdAsync(id);
        if (client is null) return NotFound();
        return View(client);
    }

    // POST /Clients/Delete/5 — confirmed deletion
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _clients.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }
}