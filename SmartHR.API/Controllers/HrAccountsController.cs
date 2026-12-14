using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartHR.API.Data;
using SmartHR.API.DTOs;
using SmartHR.API.Models;
using SmartHR.API.Services;
using System.Security.Claims;

namespace SmartHR.API.Controllers;

/// <summary>
/// HR account management. Restricted to the single SuperAdmin account.
/// Every response uses a safe DTO; PasswordHash is never returned.
/// </summary>
[Authorize(Policy = "SuperAdminOnly")]
[Route("api/[controller]")]
[ApiController]
public class HrAccountsController : ControllerBase
{
    private readonly AppDbContext _context;

    public HrAccountsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/HrAccounts
    [HttpGet]
    public async Task<IActionResult> GetHrAccounts()
    {
        var accounts = await _context.Admins
            .AsNoTracking()
            .Where(a => a.Role == Roles.Hr)
            .OrderBy(a => a.FullName)
            .ThenBy(a => a.Email)
            .Select(a => new HrAccountDto
            {
                AdminId = a.AdminId,
                Email = a.Email,
                FullName = string.IsNullOrWhiteSpace(a.FullName)
                    ? a.Email
                    : a.FullName,
                Role = a.Role,
                IsActive = a.IsActive,
                CreatedAt = a.CreatedAt,
                CreatedByAdminId = a.CreatedByAdminId,
                LastLoginAt = a.LastLoginAt,
                MustChangePassword = a.MustChangePassword,
                EmployeeCount = _context.Employees
                    .Count(e => e.HrAdminId == a.AdminId)
            })
            .ToListAsync();

        return Ok(accounts);
    }

    // GET: api/HrAccounts/5
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetHrAccount(int id)
    {
        var account = await FindHrAccountDtoAsync(id);

        if (account is null)
        {
            return NotFound(new
            {
                message = "HR account not found."
            });
        }

        return Ok(account);
    }

    // POST: api/HrAccounts
    [HttpPost]
    public async Task<IActionResult> CreateHrAccount(
        HrAccountCreateRequest request)
    {
        var email = request.Email.Trim();
        var fullName = request.FullName.Trim();
        var requestedPassword = request.Password;

        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new { message = "Email is required." });
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            return BadRequest(new { message = "Full name is required." });
        }

        if (!string.IsNullOrWhiteSpace(requestedPassword) &&
            requestedPassword.Length < 8)
        {
            return BadRequest(new
            {
                message = "Password must be at least 8 characters."
            });
        }

        if (await EmailExistsAsync(email))
        {
            return Conflict(new
            {
                message = "An account with this email already exists."
            });
        }

        var creatorId = GetCurrentAdminId();

        if (creatorId is null)
        {
            return Unauthorized(new { message = "Invalid session." });
        }

        var generatedPassword = string.IsNullOrWhiteSpace(requestedPassword)
            ? PasswordGenerator.Generate()
            : null;

        var password = generatedPassword ?? requestedPassword!;

        var account = new Admin
        {
            Email = email,
            FullName = fullName,
            // Role is always HR. Client input can never make a SuperAdmin.
            Role = Roles.Hr,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow,
            // Always taken from the authenticated JWT, never the request body.
            CreatedByAdminId = creatorId.Value,
            MustChangePassword = true
        };

        _context.Admins.Add(account);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Handles a race with the unique email index.
            return Conflict(new
            {
                message = "An account with this email already exists."
            });
        }

        var response = new HrAccountCreatedDto
        {
            AdminId = account.AdminId,
            Email = account.Email,
            FullName = account.FullName ?? account.Email,
            Role = account.Role,
            IsActive = account.IsActive,
            CreatedAt = account.CreatedAt,
            CreatedByAdminId = account.CreatedByAdminId,
            LastLoginAt = account.LastLoginAt,
            MustChangePassword = account.MustChangePassword,
            EmployeeCount = 0,
            TemporaryPassword = generatedPassword
        };

        return CreatedAtAction(
            nameof(GetHrAccount),
            new { id = account.AdminId },
            response);
    }

    // PUT: api/HrAccounts/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateHrAccount(
        int id,
        HrAccountUpdateRequest request)
    {
        var account = await FindHrAccountAsync(id);

        if (account is null)
        {
            return NotFound(new
            {
                message = "HR account not found."
            });
        }

        var email = request.Email.Trim();
        var fullName = request.FullName.Trim();

        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new { message = "Email is required." });
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            return BadRequest(new { message = "Full name is required." });
        }

        if (await EmailExistsAsync(email, id))
        {
            return Conflict(new
            {
                message = "An account with this email already exists."
            });
        }

        account.Email = email;
        account.FullName = fullName;
        // Role and password are intentionally not editable here.

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                message = "An account with this email already exists."
            });
        }

        var response = await FindHrAccountDtoAsync(id);
        return Ok(response);
    }

    // PUT: api/HrAccounts/5/status
    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> SetHrAccountStatus(
        int id,
        HrAccountStatusRequest request)
    {
        // The SuperAdmin can never deactivate their own account.
        if (!request.IsActive && id == GetCurrentAdminId())
        {
            return BadRequest(new
            {
                message = "You cannot deactivate your own account."
            });
        }

        // Keep employee reassignment and HR deactivation atomic.
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var account = await FindHrAccountAsync(id);

        if (account is null)
        {
            return NotFound(new
            {
                message = "HR account not found."
            });
        }

        if (!request.IsActive)
        {
            var employees = await _context.Employees
                .Where(e => e.HrAdminId == id)
                .ToListAsync();

            // A destination is required only when this HR owns employees.
            if (employees.Count > 0)
            {
                if (!request.ReassignToHrAdminId.HasValue)
                {
                    return BadRequest(new
                    {
                        message = "Select an active HR to transfer assigned employees."
                    });
                }

                var targetHrId = request.ReassignToHrAdminId.Value;

                if (targetHrId == id)
                {
                    return BadRequest(new
                    {
                        message = "You cannot transfer employees to the same HR account."
                    });
                }

                var targetHr = await _context.Admins
                    .FirstOrDefaultAsync(a =>
                        a.AdminId == targetHrId &&
                        a.Role == Roles.Hr &&
                        a.IsActive);

                if (targetHr is null)
                {
                    return BadRequest(new
                    {
                        message = "The selected HR account does not exist or is inactive."
                    });
                }

                // Update ownership in the existing Employees table.
                foreach (var employee in employees)
                {
                    employee.HrAdminId = targetHrId;
                }
            }

            account.IsActive = false;

            // Revoke all previously issued tokens for this HR account.
            account.TokenVersion++;
        }
        else
        {
            account.IsActive = true;
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        var response = await FindHrAccountDtoAsync(id);
        return Ok(response);
    }

    // POST: api/HrAccounts/5/reset-password
    [HttpPost("{id:int}/reset-password")]
    public async Task<IActionResult> ResetHrPassword(
        int id,
        [FromBody] HrPasswordResetRequest? request = null)
    {
        var account = await FindHrAccountAsync(id);

        if (account is null)
        {
            return NotFound(new
            {
                message = "HR account not found."
            });
        }

        var requestedPassword = request?.NewPassword;

        if (!string.IsNullOrWhiteSpace(requestedPassword) &&
            requestedPassword.Length < 8)
        {
            return BadRequest(new
            {
                message = "Password must be at least 8 characters."
            });
        }

        var generatedPassword = string.IsNullOrWhiteSpace(requestedPassword)
            ? PasswordGenerator.Generate()
            : null;

        var password = generatedPassword ?? requestedPassword!;

        account.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
        account.MustChangePassword = true;

        // Revoke all previously issued tokens for this account.
        account.TokenVersion++;

        await _context.SaveChangesAsync();

        return Ok(new HrPasswordResetResultDto
        {
            Message = "Password reset successfully.",
            TemporaryPassword = generatedPassword,
            MustChangePassword = true
        });
    }

    private int? GetCurrentAdminId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var adminId) ? adminId : null;
    }

    private Task<Admin?> FindHrAccountAsync(int id) =>
        _context.Admins.FirstOrDefaultAsync(a =>
            a.AdminId == id && a.Role == Roles.Hr);

    private Task<HrAccountDto?> FindHrAccountDtoAsync(int id) =>
        _context.Admins
            .AsNoTracking()
            .Where(a => a.AdminId == id && a.Role == Roles.Hr)
            .Select(a => new HrAccountDto
            {
                AdminId = a.AdminId,
                Email = a.Email,
                FullName = string.IsNullOrWhiteSpace(a.FullName)
                    ? a.Email
                    : a.FullName,
                Role = a.Role,
                IsActive = a.IsActive,
                CreatedAt = a.CreatedAt,
                CreatedByAdminId = a.CreatedByAdminId,
                LastLoginAt = a.LastLoginAt,
                MustChangePassword = a.MustChangePassword,
                EmployeeCount = _context.Employees
                    .Count(e => e.HrAdminId == a.AdminId)
            })
            .FirstOrDefaultAsync();

    private Task<bool> EmailExistsAsync(
        string email,
        int? excludeAdminId = null)
    {
        var normalized = email.Trim().ToLowerInvariant();

        return _context.Admins.AnyAsync(a =>
            a.Email.ToLower() == normalized &&
            (!excludeAdminId.HasValue ||
             a.AdminId != excludeAdminId.Value));
    }
}
