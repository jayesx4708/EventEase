
using Microsoft.AspNetCore.Identity;
using EventEase.API.Models;

namespace EventEase.API.Services;

public static class OrganiserSeeder
{
    public static async Task SeedOrganiserAsync(IServiceProvider serviceProvider)
    {
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        string email = "organiser@eventease.com";

        string password = Environment.GetEnvironmentVariable("EVENTEASE_ORGANISER_PASSWORD")
            ?? throw new InvalidOperationException("Organiser password is not configured.");

        var user = await userManager.FindByEmailAsync(email);

        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = "Event Organiser"
            };

            var result = await userManager.CreateAsync(user, password);

            if (!result.Succeeded)
            {
                throw new Exception(string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(user, "Event Organiser"))
        {
            await userManager.AddToRoleAsync(user, "Event Organiser");
        }
    }
}
