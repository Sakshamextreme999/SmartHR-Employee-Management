
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SmartHR.API.Data;
using SmartHR.API.DTOs;
using SmartHR.API.Services;
using System.Security.Claims;

namespace SmartHR.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly AuthTokenService _tokenService;

    public AuthController(
        AppDbContext context,
        AuthTokenService tokenService)
    {
        _context = context;
        _tokenService = tokenService;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var email = request.Email.Trim();

        var admin = await _context.Admins
            .FirstOrDefaultAsync(a => a.Email == email);

        if (admin == null ||
            !BCrypt.Net.BCrypt.Verify(request.Password, admin.PasswordHash))
        {
            return Unauthorized(new
            {
                message = "Invalid email or password."
            });
        }

        if (!admin.IsActive)
        {
            return Unauthorized(new
            {
                message = "This account is inactive. Contact a Super Admin."
            });
        }

        var token = _tokenService.CreateToken(admin);

        if (token is null)
        {
            return StatusCode(500, new
            {
                message = "JWT configuration is missing."
            });
        }

        admin.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        Response.Headers.CacheControl = "no-store";

        return Ok(new
        {
            message = admin.MustChangePassword
                ? "Login successful. You must change your temporary password."
                : "Login successful.",
            email = admin.Email,
            token = token,
            role = admin.Role,
            fullName = string.IsNullOrWhiteSpace(admin.FullName)
                ? admin.Email
                : admin.FullName,
            adminId = admin.AdminId,
            mustChangePassword = admin.MustChangePassword
        });
    }

    /// <summary>
    /// Secure self-service password change. Works even while the temporary
    /// password change is mandatory; clears the flag and revokes every
    /// previously issued token by bumping TokenVersion.
    /// </summary>
    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request)
    {
        var adminIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(adminIdValue, out var adminId))
        {
            return Unauthorized(new { message = "Invalid session." });
        }

        var admin = await _context.Admins
            .FirstOrDefaultAsync(a => a.AdminId == adminId);

        if (admin == null || !admin.IsActive)
        {
            return Unauthorized(new { message = "Account is unavailable." });
        }

        if (!BCrypt.Net.BCrypt.Verify(
                request.CurrentPassword, admin.PasswordHash))
        {
            return BadRequest(new
            {
                message = "The current password is incorrect."
            });
        }

        var newPassword = request.NewPassword;

        if (newPassword.Length < 8)
        {
            return BadRequest(new
            {
                message = "Password must be at least 8 characters."
            });
        }

        if (string.Equals(newPassword, request.CurrentPassword,
                StringComparison.Ordinal))
        {
            return BadRequest(new
            {
                message = "The new password must be different from the current password."
            });
        }

        admin.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        admin.MustChangePassword = false;
        admin.TokenVersion++;

        await _context.SaveChangesAsync();

        var token = _tokenService.CreateToken(admin);

        if (token is null)
        {
            return StatusCode(500, new
            {
                message = "JWT configuration is missing."
            });
        }

        Response.Headers.CacheControl = "no-store";

        return Ok(new
        {
            message = "Password changed successfully.",
            token = token,
            mustChangePassword = false
        });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser()
    {
        var adminIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(adminIdValue, out var adminId))
        {
            return Unauthorized(new
            {
                message = "Invalid session."
            });
        }

        var admin = await _context.Admins
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AdminId == adminId);

        if (admin == null || !admin.IsActive)
        {
            return Unauthorized(new
            {
                message = "Account is unavailable."
            });
        }

        return Ok(new
        {
            adminId = admin.AdminId,
            email = admin.Email,
            fullName = string.IsNullOrWhiteSpace(admin.FullName)
                ? admin.Email
                : admin.FullName,
            role = admin.Role,
            isActive = admin.IsActive,
            mustChangePassword = admin.MustChangePassword
        });
    }
}
