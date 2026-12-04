
using EventEase.API.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EventEase.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Super Admin,Event Organiser")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _context;

    public DashboardController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub");

        var isSuperAdmin = User.IsInRole("Super Admin");

        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var eventsQuery = _context.Events.AsQueryable();

        // Organisers can only view their own statistics
        if (!isSuperAdmin)
        {
            eventsQuery = eventsQuery.Where(e => e.OrganizerId == userId);
        }

        var totalEvents = await eventsQuery.CountAsync();

        var publishedEvents = await eventsQuery
            .CountAsync(e => e.IsPublished);

        var unpublishedEvents = totalEvents - publishedEvents;

        var totalBookings = await _context.Bookings
            .CountAsync(b => eventsQuery.Any(e => e.Id == b.EventId));

        var confirmedBookings = await _context.Bookings
            .CountAsync(b => b.Status == "Confirmed"
                && eventsQuery.Any(e => e.Id == b.EventId));

        var cancelledBookings = await _context.Bookings
            .CountAsync(b => b.Status == "Cancelled"
                && eventsQuery.Any(e => e.Id == b.EventId));

        var availableSeats = await eventsQuery
            .SumAsync(e => (int?)e.AvailableSeats) ?? 0;

        var eventStatistics = await eventsQuery
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.EventDate,
                e.Capacity,
                e.AvailableSeats,
                e.IsPublished,
                ConfirmedRegistrations = _context.Bookings
                    .Count(b => b.EventId == e.Id
                             && b.Status == "Confirmed"),
                CancelledRegistrations = _context.Bookings
                    .Count(b => b.EventId == e.Id
                             && b.Status == "Cancelled")
            })
            .OrderBy(e => e.EventDate)
            .ToListAsync();

        return Ok(new
        {
            totalEvents,
            publishedEvents,
            unpublishedEvents,
            totalBookings,
            confirmedBookings,
            cancelledBookings,
            availableSeats,
            eventStatistics
        });
    }
}
