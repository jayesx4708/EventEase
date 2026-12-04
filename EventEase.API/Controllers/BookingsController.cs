
using EventEase.API.Data;
using EventEase.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EventEase.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Participant")]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _context;

    public BookingsController(AppDbContext context)
    {
        _context = context;
    }



    // View booking history of the logged-in participant
    [HttpGet("my-bookings")]
    public async Task<IActionResult> GetMyBookings()
    {
        var participantId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                            ?? User.FindFirstValue("sub");

        if (string.IsNullOrEmpty(participantId))
            return Unauthorized();

        var bookings = await _context.Bookings
            .Where(b => b.ParticipantId == participantId)
            .OrderByDescending(b => b.BookingDate)
            .Select(b => new
            {
                b.Id,
                b.EventId,
                EventTitle = _context.Events
                    .Where(e => e.Id == b.EventId)
                    .Select(e => e.Title)
                    .FirstOrDefault(),
                b.BookingDate,
                b.Status
            })
            .ToListAsync();

        return Ok(bookings);
    }



    // Cancel a participant's confirmed booking
    [HttpDelete("{bookingId:int}")]
    public async Task<IActionResult> CancelBooking(int bookingId)
    {
        var participantId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                            ?? User.FindFirstValue("sub");

        if (string.IsNullOrEmpty(participantId))
            return Unauthorized();

        var booking = await _context.Bookings
            .FirstOrDefaultAsync(b =>
                b.Id == bookingId &&
                b.ParticipantId == participantId);

        if (booking == null)
            return NotFound(new { message = "Booking not found." });

        if (booking.Status != "Confirmed")
            return BadRequest(new { message = "This booking is already cancelled." });

        var eventItem = await _context.Events
            .FirstOrDefaultAsync(e => e.Id == booking.EventId);

        if (eventItem == null)
            return NotFound(new { message = "Event not found." });

        booking.Status = "Cancelled";

        if (eventItem.AvailableSeats < eventItem.Capacity)
        {
            eventItem.AvailableSeats++;
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Booking cancelled successfully.",
            bookingId = booking.Id,
            status = booking.Status,
            availableSeats = eventItem.AvailableSeats
        });
    }


    // Book a seat in an event
    [HttpPost("{eventId:int}")]
    public async Task<IActionResult> BookEvent(int eventId)
    {
        var participantId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                           ?? User.FindFirstValue("sub");

        if (participantId == null)
            return Unauthorized();

        var eventItem = await _context.Events
            .FirstOrDefaultAsync(e => e.Id == eventId && e.IsPublished);

        if (eventItem == null)
            return NotFound(new { message = "Published event not found." });

        if (eventItem.EventDate <= DateTime.UtcNow)
            return BadRequest(new { message = "This event has already started or ended." });

        if (eventItem.AvailableSeats <= 0)
            return BadRequest(new { message = "No seats available for this event." });

        var existingBooking = await _context.Bookings
            .AnyAsync(b => b.EventId == eventId
                        && b.ParticipantId == participantId
                        && b.Status == "Confirmed");

        if (existingBooking)
            return BadRequest(new { message = "You have already booked this event." });

        var booking = new Booking
        {
            EventId = eventId,
            ParticipantId = participantId,
            BookingDate = DateTime.UtcNow,
            Status = "Confirmed"
        };

        eventItem.AvailableSeats--;

        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Event booked successfully.",
            bookingId = booking.Id,
            eventId = eventItem.Id,
            eventTitle = eventItem.Title,
            availableSeats = eventItem.AvailableSeats
        });
    }
}
