
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventEase.Web.Models;

namespace EventEase.Web.Controllers;

[Authorize(Roles = "Participant")]
public class ParticipantController : Controller
{
    private readonly IHttpClientFactory _httpClientFactory;

    public ParticipantController(IHttpClientFactory httpClientFactory)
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

    // Display published events
    public async Task<IActionResult> Index()
    {
        var client = _httpClientFactory.CreateClient("EventEaseAPI");

        try
        {
            var response = await client.GetAsync("api/events");

            if (!response.IsSuccessStatusCode)
            {
                ViewBag.Error = "Unable to load events. Please try again.";
                return View(new List<ParticipantEventViewModel>());
            }

            var events = await response.Content
                .ReadFromJsonAsync<List<ParticipantEventViewModel>>();

            return View(events ?? new List<ParticipantEventViewModel>());
        }
        catch (HttpRequestException)
        {
            ViewBag.Error = "Cannot connect to the EventEase server.";
            return View(new List<ParticipantEventViewModel>());
        }
    }

    // Register for an event
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(int eventId)
    {
        var client = CreateAuthenticatedClient();

        try
        {
            var response = await client.PostAsync(
                $"api/bookings/{eventId}", null);

            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] =
                    "Congratulations! Your event registration is confirmed.";
            }
            else
            {
                TempData["Error"] =
                    "Registration failed. You may already have a booking or no seats may be available.";
            }
        }
        catch (HttpRequestException)
        {
            TempData["Error"] = "Unable to connect to the server.";
        }

        return RedirectToAction(nameof(Index));
    }

    // View participant booking history
    public async Task<IActionResult> MyBookings()
    {
        var client = CreateAuthenticatedClient();

        try
        {
            var response = await client.GetAsync(
                "api/bookings/my-bookings");

            if (!response.IsSuccessStatusCode)
            {
                ViewBag.Error = "Unable to load your bookings.";
                return View(new List<BookingViewModel>());
            }

            var bookings = await response.Content
                .ReadFromJsonAsync<List<BookingViewModel>>();

            return View(bookings ?? new List<BookingViewModel>());
        }
        catch (HttpRequestException)
        {
            ViewBag.Error = "Cannot connect to the EventEase server.";
            return View(new List<BookingViewModel>());
        }
    }

    // Cancel a booking
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelBooking(int bookingId)
    {
        var client = CreateAuthenticatedClient();

        try
        {
            var response = await client.DeleteAsync(
                $"api/bookings/{bookingId}");

            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] =
                    "Your booking has been cancelled successfully.";
            }
            else
            {
                TempData["Error"] =
                    "Unable to cancel this booking. It may already be cancelled.";
            }
        }
        catch (HttpRequestException)
        {
            TempData["Error"] = "Unable to connect to the server.";
        }

        return RedirectToAction(nameof(MyBookings));
    }
}
