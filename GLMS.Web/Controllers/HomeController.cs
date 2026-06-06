using System.Diagnostics;
using GLMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GLMS.Web.Controllers;

public class HomeController : Controller
{
    // GET /Home/Index -> welcome page. Unassigned users are redirected to the holding page
    [AllowAnonymous]
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true && User.IsInRole("Unassigned"))
            return RedirectToAction(nameof(Unassigned));

        return View();
    }

    // GET /Home/Unassigned -> holding page shown to authenticated users awaiting role assignment
    [AllowAnonymous]
    public IActionResult Unassigned() => View();

    // GET /Home/PageNotFound -> shown when a resource returns 404, including role-restricted pages
    [AllowAnonymous]
    public IActionResult PageNotFound() => View();

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
