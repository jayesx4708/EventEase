
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventEase.Web.Models;

namespace EventEase.Web.Controllers;

[Authorize(Roles = "Super Admin")]
public class AdminController : Controller
{
    private readonly IHttpClientFactory _httpClientFactory;

    public AdminController(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _httpClientFactory.CreateClient("EventEaseAPI");
        var token = User.FindFirst("access_token")?.Value;

        if (!string.IsNullOrWhiteSpace(token))
        {
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        return client;
    }

    public async Task<IActionResult> Index()
    {
        var client = CreateAuthenticatedClient();

        try
        {
            var response = await client.GetAsync("api/dashboard/summary");

            if (!response.IsSuccessStatusCode)
            {
                ViewBag.Error = "Unable to load platform statistics.";
                return View();
            }

            var summary = await response.Content
                .ReadFromJsonAsync<DashboardSummary>();

            return View(summary);
        }
        catch (HttpRequestException)
        {
            ViewBag.Error = "Cannot connect to the API.";
            return View();
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var client = CreateAuthenticatedClient();

        try
        {
            var response = await client.GetAsync($"api/events/{id}");

            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = "Unable to find this event.";
                return RedirectToAction(nameof(Index));
            }

            var model = await response.Content.ReadFromJsonAsync<EventViewModel>();

            if (model == null)
            {
                TempData["Error"] = "Unable to load event details.";
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }
        catch (HttpRequestException)
        {
            TempData["Error"] = "Cannot connect to the API.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EventViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var client = CreateAuthenticatedClient();

        var updateData = new
        {
            model.Title,
            model.Description,
            model.Category,
            model.Venue,
            model.EventDate,
            model.Capacity
        };

        try
        {
            var response = await client.PutAsJsonAsync(
                $"api/events/{id}", updateData);

            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = "Event updated successfully.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty,
                "Unable to update event. Check the event date and capacity.");

            return View(model);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty,
                "Cannot connect to the API.");

            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(int id)
    {
        var client = CreateAuthenticatedClient();

        try
        {
            var response = await client.PatchAsync(
                $"api/events/{id}/publish", null);

            TempData[response.IsSuccessStatusCode ? "Success" : "Error"] =
                response.IsSuccessStatusCode
                    ? "Event publication status updated."
                    : "Unable to change event publication status.";
        }
        catch (HttpRequestException)
        {
            TempData["Error"] = "Cannot connect to the API.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var client = CreateAuthenticatedClient();

        try
        {
            var response = await client.DeleteAsync($"api/events/{id}");

            TempData[response.IsSuccessStatusCode ? "Success" : "Error"] =
                response.IsSuccessStatusCode
                    ? "Event deleted successfully."
                    : "Unable to delete this event.";
        }
        catch (HttpRequestException)
        {
            TempData["Error"] = "Cannot connect to the API.";
        }

        return RedirectToAction(nameof(Index));
    }
}
