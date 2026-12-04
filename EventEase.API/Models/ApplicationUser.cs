using Microsoft.AspNetCore.Identity;

namespace EventEase.API.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}