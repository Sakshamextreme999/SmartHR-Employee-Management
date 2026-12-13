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
            .FirstOrDefaultAsync(a => a.Email == email);

        if (existingAdmin is null)
        {
            var admin = new Admin
            {
                Email = email.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                FullName = "System Administrator",
                Role = Roles.SuperAdmin,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            context.Admins.Add(admin);
            await context.SaveChangesAsync();

            return;
        }

        var changed = false;

        // The seeded account is the single SuperAdmin. Never reset its
        // password or change its email; only repair metadata that older
        // databases did not have.
        if (existingAdmin.Role != Roles.SuperAdmin)
        {
            existingAdmin.Role = Roles.SuperAdmin;
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(existingAdmin.FullName))
        {
            existingAdmin.FullName = "System Administrator";
            changed = true;
        }

        if (!existingAdmin.IsActive)
        {
            existingAdmin.IsActive = true;
            changed = true;
        }

        if (changed)
        {
            await context.SaveChangesAsync();
        }
    }
}
