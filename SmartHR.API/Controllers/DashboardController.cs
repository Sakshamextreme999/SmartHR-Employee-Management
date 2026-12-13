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
/// Backend-calculated dashboard analytics. The same endpoint serves both
/// roles, but the data set is scoped by the authenticated account:
/// HR only ever receives statistics for employees it owns, and the
/// SuperAdmin-only sections are null for HR.
/// </summary>
[Authorize]
[Route("api/[controller]")]
[ApiController]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _context;

    public DashboardController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/Dashboard/summary
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        if (User.IsInRole(Roles.Hr))
        {
            var adminId = GetCurrentAdminId();

            if (adminId is null)
                return Unauthorized(new { message = "Invalid session." });

            return Ok(await BuildSummaryAsync(adminId));
        }

        if (!User.IsInRole(Roles.SuperAdmin))
            return Forbid();

        return Ok(await BuildSummaryAsync(null));
    }

    /// <summary>
    /// When adminId is null the summary covers every employee (SuperAdmin);
    /// otherwise it is restricted to that HR account's own employees.
    /// </summary>
    private async Task<DashboardSummaryDto> BuildSummaryAsync(int? adminId)
    {
        var isSuperAdmin = adminId is null;

        var employees = _context.Employees.AsNoTracking();

        if (!isSuperAdmin)
            employees = employees.Where(e => e.HrAdminId == adminId);

        var totalEmployees = await employees.CountAsync();

        var activeEmployees = await employees
            .CountAsync(e => e.Status == OnboardingRules.StatusActive);

        var totalDepartments = await _context.Departments.CountAsync();

        var departmentRows = await employees
            .GroupBy(e => e.DepartmentId)
            .Select(g => new
            {
                DepartmentId = g.Key,
                Count = g.Count()
            })
            .ToListAsync();

        var departmentNames = await _context.Departments
            .ToDictionaryAsync(d => d.DepartmentId, d => d.DepartmentName);

        var departments = departmentRows
            .Select(row => new DepartmentStatDto
            {
                Name = departmentNames.TryGetValue(
                    row.DepartmentId, out var name)
                    ? name
                    : "Unknown",
                Count = row.Count,
                Percent = totalEmployees == 0
                    ? 0
                    : (int)Math.Round(
                        row.Count * 100.0 / totalEmployees)
            })
            .OrderByDescending(d => d.Count)
            .ThenBy(d => d.Name)
            .ToList();

        var onboardingRows = await employees
            .GroupBy(e => e.OnboardingStatus)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToListAsync();

        int CountStatus(string status) =>
            onboardingRows.FirstOrDefault(r => r.Status == status)?.Count ?? 0;

        var taskStats = await _context.OnboardingTasks
            .AsNoTracking()
            .Where(t => t.Employee != null &&
                (isSuperAdmin || t.Employee.HrAdminId == adminId))
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Mandatory = g.Count(t => t.IsMandatory),
                VerifiedMandatory = g.Count(
                    t => t.IsMandatory && t.IsVerified)
            })
            .FirstOrDefaultAsync();

        var summary = new DashboardSummaryDto
        {
            Scope = isSuperAdmin ? Roles.SuperAdmin : Roles.Hr,
            TotalEmployees = totalEmployees,
            ActiveEmployees = activeEmployees,
            InactiveEmployees = totalEmployees - activeEmployees,
            TotalDepartments = totalDepartments,
            Departments = departments,
            Onboarding = new OnboardingOverviewDto
            {
                NotStarted = CountStatus(OnboardingRules.StatusNotStarted),
                InProgress = CountStatus(OnboardingRules.StatusInProgress),
                Completed = CountStatus(OnboardingRules.StatusCompleted),
                MandatoryTasks = taskStats?.Mandatory ?? 0,
                VerifiedMandatoryTasks = taskStats?.VerifiedMandatory ?? 0
            }
        };

        if (isSuperAdmin)
        {
            var hrStats = await _context.Admins
                .AsNoTracking()
                .Where(a => a.Role == Roles.Hr)
                .GroupBy(_ => 1)
                .Select(g => new HrAccountStatsDto
                {
                    Total = g.Count(),
                    Active = g.Count(a => a.IsActive),
                    Inactive = g.Count(a => !a.IsActive)
                })
                .FirstOrDefaultAsync();

            var distributionRows = await _context.Employees
                .AsNoTracking()
                .GroupBy(e => e.HrAdminId)
                .Select(g => new
                {
                    HrAdminId = g.Key,
                    Total = g.Count(),
                    Active = g.Count(
                        e => e.Status == OnboardingRules.StatusActive)
                })
                .ToListAsync();

            var hrNames = await _context.Admins
                .AsNoTracking()
                .Where(a => a.Role == Roles.Hr)
                .ToDictionaryAsync(
                    a => a.AdminId,
                    a => string.IsNullOrWhiteSpace(a.FullName)
                        ? a.Email
                        : a.FullName);

            var distribution = distributionRows
                .Select(row => new HrDistributionDto
                {
                    HrAdminId = row.HrAdminId,
                    Name = row.HrAdminId is null
                        ? "Unassigned"
                        : hrNames.TryGetValue(
                            row.HrAdminId.Value, out var name)
                            ? name
                            : "Former account",
                    Total = row.Total,
                    Active = row.Active
                })
                .OrderByDescending(d => d.Total)
                .ThenBy(d => d.Name)
                .ToList();

            summary.HrAccounts = hrStats ?? new HrAccountStatsDto();
            summary.HrDistribution = distribution;
        }

        return summary;
    }

    private int? GetCurrentAdminId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var adminId) ? adminId : null;
    }
}
