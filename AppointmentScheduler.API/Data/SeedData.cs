
using AppointmentScheduler.API.Models;
using AppointmentScheduler.API.Services;
using Microsoft.EntityFrameworkCore;

namespace AppointmentScheduler.API.Data;

public static class SeedData
{
    public static async Task InitializeAsync(
        ApplicationDbContext context,
        AuthService authService,
        IConfiguration configuration)
    {
        var adminName = configuration["SeedAccounts:Admin:FullName"];
        var adminEmail = configuration["SeedAccounts:Admin:Email"];
        var adminPassword = configuration["SeedAccounts:Admin:Password"];

        var providerName = configuration["SeedAccounts:Provider:FullName"];
        var providerEmail = configuration["SeedAccounts:Provider:Email"];
        var providerPassword = configuration["SeedAccounts:Provider:Password"];

        if (string.IsNullOrWhiteSpace(adminName) ||
            string.IsNullOrWhiteSpace(adminEmail) ||
            string.IsNullOrWhiteSpace(adminPassword) ||
            string.IsNullOrWhiteSpace(providerName) ||
            string.IsNullOrWhiteSpace(providerEmail) ||
            string.IsNullOrWhiteSpace(providerPassword))
        {
            throw new InvalidOperationException(
                "Seed account settings are missing.");
        }

        var admin = await context.Users
            .FirstOrDefaultAsync(u => u.Email == adminEmail);

        if (admin == null)
        {
            admin = new User
            {
                FullName = adminName,
                Email = adminEmail,
                Role = "Admin"
            };

            admin.PasswordHash =
                authService.HashPassword(admin, adminPassword);

            context.Users.Add(admin);
        }
        else
{
    if (admin.Role != "Admin")
    {
        throw new InvalidOperationException(
            "The configured Admin email belongs to a non-Admin account.");
    }

    admin.PasswordHash = authService.HashPassword(
        admin, adminPassword);
}

        var providerUser = await context.Users
            .FirstOrDefaultAsync(u => u.Email == providerEmail);

        if (providerUser == null)
        {
            providerUser = new User
            {
                FullName = providerName,
                Email = providerEmail,
                Role = "Provider"
            };

            providerUser.PasswordHash =
                authService.HashPassword(providerUser, providerPassword);

            context.Users.Add(providerUser);
        }
        else if (providerUser.Role != "Provider")
        {
            throw new InvalidOperationException(
                "The configured Provider email belongs to a non-Provider account.");
        }

        await context.SaveChangesAsync();

        var providerProfile = await context.Providers
            .FirstOrDefaultAsync(p => p.UserId == providerUser.UserId);

        if (providerProfile == null)
        {
            providerProfile = new Provider
            {
                UserId = providerUser.UserId,
                Specialization = "General Practitioner",
                Description = "Sample provider for appointment scheduling."
            };

            context.Providers.Add(providerProfile);
            await context.SaveChangesAsync();
        }
    }
}
