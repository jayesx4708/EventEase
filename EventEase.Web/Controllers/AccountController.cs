
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using EventEase.Web.Models;

namespace EventEase.Web.Controllers;

public class AccountController : Controller
{
    private readonly IHttpClientFactory _httpClientFactory;

    public AccountController(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    // Display Login Page
    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    // Process Login
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var client = _httpClientFactory.CreateClient("EventEaseAPI");

        var response = await client.PostAsJsonAsync("api/auth/login", new
        {
            model.Email,
            model.Password
        });

        if (!response.IsSuccessStatusCode)
        {
            ModelState.AddModelError(
                string.Empty,
                "Invalid email or password.");

            return View(model);
        }

        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();

        if (result == null || string.IsNullOrWhiteSpace(result.Token))
        {
            ModelState.AddModelError(
                string.Empty,
                "Unable to process login.");

            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, result.UserId),
            new(ClaimTypes.Name, result.FullName),
            new(ClaimTypes.Email, result.Email),
            new("access_token", result.Token)
        };

        foreach (var role in result.Roles ?? [])
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);

        var principal = new ClaimsPrincipal(identity);

        var properties = new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(1)
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            properties);

        // Role-based redirection
        if (result.Roles?.Contains("Super Admin") == true)
        {
            return RedirectToAction("Index", "Admin");
        }

        if (result.Roles?.Contains("Event Organiser") == true)
        {
            return RedirectToAction("Index", "Organiser");
        }

        if (result.Roles?.Contains("Participant") == true)
        {
            return RedirectToAction("Index", "Participant");
        }

        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        ModelState.AddModelError(
            string.Empty,
            "Your account does not have a valid application role.");

        return View(model);
    }

    // Display Registration Page
    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    // Process Registration
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var client = _httpClientFactory.CreateClient("EventEaseAPI");

        var response = await client.PostAsJsonAsync("api/auth/register", new
        {
            model.FullName,
            model.Email,
            model.Password
        });

        if (!response.IsSuccessStatusCode)
        {
            ModelState.AddModelError(
                string.Empty,
                "Registration failed. This email may already be registered.");

            return View(model);
        }

        TempData["Success"] = "Registration successful! Please log in.";

        return RedirectToAction(nameof(Login));
    }

    // Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return RedirectToAction("Index", "Home");
    }
}

// API Login Response Model
public class AuthResponse
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = [];
}
