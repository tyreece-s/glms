using GLMS.Web.Services;
using GLMS.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GLMS.Web.Controllers;

/*
AuthController:
-> Handles HTTP requests for authentication actions
-> Calls IApiAuthService which forwards credentials to GLMS.API
-> Stores the returned JWT in an HttpOnly cookie for subsequent API calls
*/

[AllowAnonymous]
public class AuthController(IAuthService authService) : Controller
{
    private readonly IAuthService _authService = authService;

    // GET /Auth/Register -> show registration form
    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    // POST /Auth/Register -> register user via API and issue auth cookie
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(AuthViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var (isSuccess, token, error) = await _authService.RegisterAsync(model);
        if (!isSuccess)
        {
            ModelState.AddModelError(string.Empty, error ?? "Registration failed.");
            return View(model);
        }

        Response.Cookies.Append("glms_auth", token!, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddDays(7)
        });

        return RedirectToAction("Index", "Home");
    }

    // GET /Auth/Login -> show login form
    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    // POST /Auth/Login -> authenticate via API and issue auth cookie
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(AuthViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var (isSuccess, token, error) = await _authService.LoginAsync(model);
        if (!isSuccess)
        {
            ModelState.AddModelError(string.Empty, error ?? "Login failed.");
            return View(model);
        }

        Response.Cookies.Append("glms_auth", token!, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddDays(7)
        });

        return RedirectToAction("Index", "Home");
    }

    // POST /Auth/Logout -> clear auth cookie and return to login
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        Response.Cookies.Delete("glms_auth");
        return RedirectToAction("Login");
    }
}
