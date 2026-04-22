using GLMS.Web.Services;
using GLMS.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GLMS.Web.Controllers;

/*
AuthController:
-> Handles HTTP requests for authentication actions 
-> Delegates authentication business logic to AuthService
-> Manages ModelState, cookies, and redirects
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

    // POST /Auth/Register -> register user and issue auth cookie
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(AuthViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _authService.RegisterAsync(model);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);
            return View(model);
        }

        Response.Cookies.Append("glms_auth", result.Token, new CookieOptions { HttpOnly = true, Expires = DateTimeOffset.UtcNow.AddDays(7) });
        return RedirectToAction("Index", "Home");
    }

    // GET /Auth/Login -> show login form
    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    // POST /Auth/Login -> login user and issue auth cookie
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(AuthViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _authService.LoginAsync(model);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);
            return View(model);
        }

        Response.Cookies.Append("glms_auth", result.Token, new CookieOptions { HttpOnly = true, Expires = DateTimeOffset.UtcNow.AddDays(7) });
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
