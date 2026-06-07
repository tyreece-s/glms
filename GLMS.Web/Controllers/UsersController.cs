using GLMS.Web.Services;
using GLMS.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GLMS.Web.Controllers;

/*
UsersController:
-> Admin-only: list users, view details, assign roles
-> No Create/Delete — users self-register via Firebase Auth
-> Delegates to IUserService (HttpClient wrapper for GLMS.API /api/users/*)
*/

[Authorize(Roles = "Admin")]
public class UsersController(IUserService users, IClientService clients) : Controller
{
    private readonly IUserService _users = users;
    private readonly IClientService _clients = clients;

    // GET /Users
    public async Task<IActionResult> Index()
    {
        var all = await _users.GetAllAsync();
        var allClients = await _clients.GetAllAsync();

        ViewBag.ClientNames = allClients.ToDictionary(c => c.Id, c => c.Name);
        return View(all);
    }

    // GET /Users/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var all = await _users.GetAllAsync();
        var user = all.FirstOrDefault(u => u.Id == id);
        if (user is null) return NotFound();

        if (user.ClientId.HasValue)
        {
            var client = await _clients.GetByIdAsync(user.ClientId.Value);
            ViewBag.ClientName = client?.Name;
        }

        return View(user);
    }

    // GET /Users/AssignRole/5
    public async Task<IActionResult> AssignRole(int id)
    {
        var all = await _users.GetAllAsync();
        var user = all.FirstOrDefault(u => u.Id == id);
        if (user is null) return NotFound();

        var vm = new AssignRoleViewModel
        {
            UserId = user.Id,
            UserDisplayName = user.Name,
            CurrentRole = user.Role,
            Role = user.Role,
            ClientId = user.ClientId
        };

        await PopulateDropdowns(vm);
        return View(vm);
    }

    // POST /Users/AssignRole/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignRole(int id, AssignRoleViewModel vm)
    {
        if (vm.Role == "Client" && (vm.ClientId is null || vm.ClientId == 0))
            ModelState.AddModelError(nameof(vm.ClientId), "A client must be selected when assigning the Client role.");

        if (!ModelState.IsValid)
        {
            await PopulateDropdowns(vm);
            return View(vm);
        }

        var clientId = vm.ClientId is 0 ? null : vm.ClientId;
        var error = await _users.AssignRoleAsync(id, vm.Role, clientId);
        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            await PopulateDropdowns(vm);
            return View(vm);
        }

        return RedirectToAction(nameof(Index));
    }

    // GET /Users/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var all = await _users.GetAllAsync();
        var user = all.FirstOrDefault(u => u.Id == id);
        if (user is null) return NotFound();
        return View(user);
    }

    // POST /Users/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var error = await _users.DeleteAsync(id);
        if (error is not null)
        {
            var all = await _users.GetAllAsync();
            var user = all.FirstOrDefault(u => u.Id == id);
            if (user is null) return NotFound();
            ModelState.AddModelError(string.Empty, error);
            return View(user);
        }

        return RedirectToAction(nameof(Index));
    }

    private static readonly string[] _roles = ["Admin", "Manager", "Sales", "Client", "Unassigned"];

    private async Task PopulateDropdowns(AssignRoleViewModel vm)
    {
        vm.RoleOptions = [.. _roles.Select(r => new SelectListItem(r, r))];

        var allClients = await _clients.GetAllAsync();
        vm.ClientOptions =
        [
            new SelectListItem("— Select a Client —", "0"),
            .. allClients.Select(c => new SelectListItem(c.Name, c.Id.ToString()))
        ];
    }
}
