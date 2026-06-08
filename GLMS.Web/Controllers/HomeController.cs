using System.Diagnostics;
using GLMS.Web.Models;
using GLMS.Web.Models.Enums;
using GLMS.Web.Services;
using GLMS.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GLMS.Web.Controllers;

public class HomeController(
    IClientService clients,
    IContractService contracts,
    IServiceRequestService serviceRequests,
    IUserService users) : Controller
{
    private readonly IClientService _clients = clients;
    private readonly IContractService _contracts = contracts;
    private readonly IServiceRequestService _serviceRequests = serviceRequests;
    private readonly IUserService _users = users;

    /* GET / — public landing -> Admin/Manager skip straight to Dashboard */
    [AllowAnonymous]
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true && User.IsInRole("Unassigned"))
            return RedirectToAction(nameof(Unassigned));

        if (User.IsInRole("Admin") || User.IsInRole("Manager"))
            return RedirectToAction(nameof(Dashboard));

        return View();
    }

    /* GET /Home/Dashboard —> Admin and Manager only */
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Dashboard()
    {
        var allClients = await _clients.GetAllAsync();
        var allContracts = await _contracts.GetAllAsync();
        var allSRs = await _serviceRequests.GetAllAsync();

        var today = DateTime.Today;
        var in30 = today.AddDays(30);

        var expiringContracts = allContracts
            .Where(c => c.Status == ContractStatus.Active && c.EndDate >= today && c.EndDate <= in30)
            .OrderBy(c => c.EndDate)
            .Take(5)
            .ToList();

        var recentSRs = allSRs
            .OrderByDescending(sr => sr.CreatedAt)
            .Take(5)
            .ToList();

        var vm = new DashboardViewModel
        {
            TotalClients = allClients.Count,
            TotalContracts = allContracts.Count,
            ActiveContracts = allContracts.Count(c => c.Status == ContractStatus.Active),
            ExpiringContractsCount = expiringContracts.Count,
            TotalServiceRequests = allSRs.Count,
            PendingServiceRequests = allSRs.Count(sr => sr.Status == ServiceRequestStatus.Pending),
            InProgressServiceRequests = allSRs.Count(sr => sr.Status == ServiceRequestStatus.InProgress),
            TotalZarValue = allSRs.Sum(sr => sr.CostZar),
            RecentServiceRequests = recentSRs,
            ExpiringContracts = expiringContracts,
        };

        if (User.IsInRole("Admin"))
        {
            var allUsers = await _users.GetAllAsync();
            vm.TotalUsers = allUsers.Count;
            vm.UnassignedUsers = allUsers.Count(u => u.Role == "Unassigned");
            vm.UnassignedUserList = allUsers.Where(u => u.Role == "Unassigned").ToList();
        }

        return View(vm);
    }

    /* GET /Home/Unassigned —> holding page for users awaiting role assignment */
    [AllowAnonymous]
    public IActionResult Unassigned() => View();

    /* GET /Home/PageNotFound —> 404 + 403 handler */
    [AllowAnonymous]
    public IActionResult PageNotFound() => View();

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
