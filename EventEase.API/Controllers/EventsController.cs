
using EventEase.API.Data;
using EventEase.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EventEase.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly AppDbContext _context;

    public EventsController(AppDbContext context)
    {
        _context = context;
    }

    // Get all published events
    [HttpGet]
    public async Task<IActionResult> GetPublishedEvents()
    {
        var events = await _context.Events
            .Where(e => e.IsPublished)
            .OrderBy(e => e.EventDate)
            .ToListAsync();

        return Ok(events);
    }

    // Get a published event publicly, or an organiser's own draft
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetEvent(int id)
    {
        var eventItem = await _context.Events
            .FirstOrDefaultAsync(e => e.Id == id);

        if (eventItem == null)
            return NotFound(new { message = "Event not found." });

        if (!eventItem.IsPublished)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                         ?? User.FindFirstValue("sub");

            var isSuperAdmin = User.IsInRole("Super Admin");

            if (string.IsNullOrEmpty(userId) ||
                (!isSuperAdmin &&
                 (!User.IsInRole("Event Organiser") ||
                  eventItem.OrganizerId != userId)))
            {
                return NotFound(new { message = "Event not found." });
            }
        }

        return Ok(eventItem);
    }

    // Create event
    [HttpPost]
    [Authorize(Roles = "Event Organiser,Super Admin")]
    public async Task<IActionResult> CreateEvent(CreateEventDto dto)
    {
        if (dto.EventDate <= DateTime.UtcNow)
            return BadRequest(new { message = "Event date must be in the future." });

        if (dto.Capacity <= 0)
            return BadRequest(new { message = "Capacity must be greater than zero." });

        var organizerId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue("sub");

        if (organizerId == null)
            return Unauthorized();

        var eventItem = new Event
        {
            Title = dto.Title,
            Description = dto.Description,
            Category = dto.Category,
            Venue = dto.Venue,
            EventDate = dto.EventDate,
            Capacity = dto.Capacity,
            AvailableSeats = dto.Capacity,
            IsPublished = false,
            OrganizerId = organizerId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Events.Add(eventItem);
        await _context.SaveChangesAsync();

        return Ok(eventItem);
    }

    // Update event
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Event Organiser,Super Admin")]
    public async Task<IActionResult> UpdateEvent(int id, UpdateEventDto dto)
    {
        var eventItem = await _context.Events.FindAsync(id);

        if (eventItem == null)
            return NotFound(new { message = "Event not found." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub");

        var isSuperAdmin = User.IsInRole("Super Admin");

        if (!isSuperAdmin && eventItem.OrganizerId != userId)
            return Forbid();

        if (dto.EventDate <= DateTime.UtcNow)
            return BadRequest(new { message = "Event date must be in the future." });

        if (dto.Capacity <= 0)
            return BadRequest(new { message = "Capacity must be greater than zero." });

        var bookedSeats = eventItem.Capacity - eventItem.AvailableSeats;

        if (dto.Capacity < bookedSeats)
            return BadRequest(new
            {
                message = "Capacity cannot be lower than already booked seats."
            });

        eventItem.Title = dto.Title;
        eventItem.Description = dto.Description;
        eventItem.Category = dto.Category;
        eventItem.Venue = dto.Venue;
        eventItem.EventDate = dto.EventDate;
        eventItem.Capacity = dto.Capacity;
        eventItem.AvailableSeats = dto.Capacity - bookedSeats;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Event updated successfully.", eventItem });
    }

    // Publish or unpublish event
    [HttpPatch("{id:int}/publish")]
    [Authorize(Roles = "Event Organiser,Super Admin")]
    public async Task<IActionResult> TogglePublish(int id)
    {
        var eventItem = await _context.Events.FindAsync(id);

        if (eventItem == null)
            return NotFound(new { message = "Event not found." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub");

        var isSuperAdmin = User.IsInRole("Super Admin");

        if (!isSuperAdmin && eventItem.OrganizerId != userId)
            return Forbid();

        eventItem.IsPublished = !eventItem.IsPublished;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = eventItem.IsPublished
                ? "Event published successfully."
                : "Event unpublished successfully.",
            eventItem.IsPublished
        });
    }

    // Delete event only if it has no booking history
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Event Organiser,Super Admin")]
    public async Task<IActionResult> DeleteEvent(int id)
    {
        var eventItem = await _context.Events.FindAsync(id);

        if (eventItem == null)
            return NotFound(new { message = "Event not found." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub");

        var isSuperAdmin = User.IsInRole("Super Admin");

        if (!isSuperAdmin && eventItem.OrganizerId != userId)
            return Forbid();

        var hasBookings = await _context.Bookings
            .AnyAsync(b => b.EventId == id);

        if (hasBookings)
            return Conflict(new
            {
                message = "This event has booking history and cannot be deleted."
            });

        _context.Events.Remove(eventItem);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Event deleted successfully." });
    }
}

// DTOs
public class CreateEventDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public int Capacity { get; set; }
}

public class UpdateEventDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public int Capacity { get; set; }
}
