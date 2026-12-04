
using Microsoft.AspNetCore.Identity;
using EventEase.API.Models;

namespace EventEase.API.Data;

public static class AdminSeeder
{
    public static async Task SeedAsync(
        UserManager<ApplicationUser> userManager)
    {
        const string email = "admin@eventease.com";

        string password = Environment.GetEnvironmentVariable("EVENTEASE_ADMIN_PASSWORD")
            ?? throw new InvalidOperationException("Admin password is not configured.");

        var user = await userManager.FindByEmailAsync(email);

        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = "EventEase Super Admin",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, password);

            if (!result.Succeeded)
                throw new Exception(string.Join(
                    ", ", result.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(user, "Super Admin"))
        {
            await userManager.AddToRoleAsync(user, "Super Admin");
        }
    }
}
