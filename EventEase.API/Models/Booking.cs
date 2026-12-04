namespace EventEase.API.Models;

public class Booking
{
    public int Id { get; set; }

    public int EventId { get; set; }

    public string ParticipantId { get; set; } = string.Empty;

    public DateTime BookingDate { get; set; } = DateTime.UtcNow;

    public string Status { get; set; } = "Confirmed";
}