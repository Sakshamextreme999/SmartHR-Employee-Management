
using Microsoft.EntityFrameworkCore;
using SmartHR.API.Models;

namespace SmartHR.API.Data;

public static class AdminSeeder
{
    public static async Task SeedAdminAsync(
        AppDbContext context,
        IConfiguration configuration)
    {
        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Admin credentials are missing from User Secrets.");
        }

        var existingAdmin = await context.Admins
            .AnyAsync(a => a.Email == email);

        if (existingAdmin)
            return;

        var admin = new Admin
        {
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password)
        };

        context.Admins.Add(admin);
        await context.SaveChangesAsync();
    }
}
