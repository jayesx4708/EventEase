
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventEase.Web.Models;

namespace EventEase.Web.Controllers;

[Authorize(Roles = "Event Organiser")]
public class OrganiserController : Controller
{
    private readonly IHttpClientFactory _httpClientFactory;

    public OrganiserController(IHttpClientFactory httpClientFactory)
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
                ViewBag.Error = "Unable to load dashboard statistics.";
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
    public IActionResult Create()
    {
        return View(new EventViewModel
        {
            EventDate = DateTime.Now.AddDays(7)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EventViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var client = CreateAuthenticatedClient();

        try
        {
            var response = await client.PostAsJsonAsync("api/events", model);

            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = "Event created successfully!";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty,
                "Unable to create event. Please check your details and permissions.");

            return View(model);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty,
                "Unable to connect to the API.");
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(int id)
    {
        var client = CreateAuthenticatedClient();

        var response = await client.PatchAsync(
            $"api/events/{id}/publish", null);

        TempData[response.IsSuccessStatusCode ? "Success" : "Error"] =
            response.IsSuccessStatusCode
                ? "Event publish status updated successfully."
                : "Unable to update event publish status.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var client = CreateAuthenticatedClient();

        var response = await client.DeleteAsync($"api/events/{id}");

        TempData[response.IsSuccessStatusCode ? "Success" : "Error"] =
            response.IsSuccessStatusCode
                ? "Event deleted successfully."
                : "Unable to delete event. It may have booking history.";

        return RedirectToAction(nameof(Index));
    }


    // Display edit event form
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"api/events/{id}");

        if (!response.IsSuccessStatusCode)
            return NotFound();

        var eventItem = await response.Content
            .ReadFromJsonAsync<EventViewModel>();

        if (eventItem == null)
            return NotFound();

        return View(eventItem);
    }

    // Save edited event
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EventViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var client = CreateAuthenticatedClient();

        var response = await client.PutAsJsonAsync(
            $"api/events/{id}", model);

        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Event updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty,
            "Unable to update event. Please check your details.");

        return View(model);
    }

}

public class DashboardSummary
{
    public int TotalEvents { get; set; }
    public int PublishedEvents { get; set; }
    public int UnpublishedEvents { get; set; }
    public int TotalBookings { get; set; }
    public int ConfirmedBookings { get; set; }
    public int CancelledBookings { get; set; }
    public int AvailableSeats { get; set; }
    public List<EventStatistics> EventStatistics { get; set; } = [];
}

public class EventStatistics
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public int Capacity { get; set; }
    public int AvailableSeats { get; set; }
    public bool IsPublished { get; set; }
    public int ConfirmedRegistrations { get; set; }
    public int CancelledRegistrations { get; set; }
}
