
using System.ComponentModel.DataAnnotations;

namespace EventEase.Web.Models;

public class EventViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [Required]
    public string Category { get; set; } = string.Empty;

    [Required]
    public string Venue { get; set; } = string.Empty;

    [Required]
    public DateTime EventDate { get; set; }

    [Required]
    [Range(1, 100000)]
    public int Capacity { get; set; }
}
