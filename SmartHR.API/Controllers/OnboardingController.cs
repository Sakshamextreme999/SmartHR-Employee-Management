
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
/// Per-employee onboarding checklist.
///
/// Access rules mirror Phase 4 employee ownership:
///   * HR can read and manage tasks only for employees it owns.
///   * SuperAdmin has global read-only access.
///   * Cross-HR requests return 404 so record existence is not leaked.
///   * The employee onboarding status is derived from the checklist via
///     the shared OnboardingRules (mandatory-task aware).
/// </summary>
[Authorize]
[Route("api/employees/{employeeId:int}/onboarding")]
[ApiController]
public class OnboardingController : ControllerBase
{
    private readonly AppDbContext _context;

    public OnboardingController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/employees/1/onboarding
    [HttpGet]
    public async Task<IActionResult> GetTasks(int employeeId)
    {
        if (User.IsInRole(Roles.Hr))
        {
            var adminId = GetCurrentAdminId();

            if (adminId is null)
                return Unauthorized(new { message = "Invalid session." });

            var ownsEmployee = await _context.Employees
                .AsNoTracking()
                .AnyAsync(e =>
                    e.EmployeeId == employeeId &&
                    e.HrAdminId == adminId);

            if (!ownsEmployee)
                return NotFound(new { message = "Employee not found." });
        }
        else if (User.IsInRole(Roles.SuperAdmin))
        {
            var exists = await _context.Employees
                .AsNoTracking()
                .AnyAsync(e => e.EmployeeId == employeeId);

            if (!exists)
                return NotFound(new { message = "Employee not found." });
        }
        else
        {
            return Forbid();
        }

        return Ok(await BuildSummaryAsync(employeeId));
    }

    // POST: api/employees/1/onboarding
    [HttpPost]
    [Authorize(Policy = "HrOnly")]
    public async Task<IActionResult> CreateTask(
        int employeeId,
        OnboardingTaskUpsertRequest request)
    {
        var adminId = GetCurrentAdminId();

        if (adminId is null)
            return Unauthorized(new { message = "Invalid session." });

        var employee = await FindOwnedEmployeeWithTasksAsync(
            employeeId,
            adminId.Value);

        if (employee is null)
            return NotFound(new { message = "Employee not found." });

        var task = new OnboardingTask
        {
            EmployeeId = employeeId,
            Title = request.Title.Trim(),
            Category = request.Category.Trim(),
            IsMandatory = request.IsMandatory,
            Notes = string.IsNullOrWhiteSpace(request.Notes)
                ? null
                : request.Notes.Trim(),
            SortOrder = request.SortOrder ?? NextSortOrder(employee),
            IsVerified = false,
            CreatedAt = DateTime.UtcNow
        };

        employee.OnboardingTasks.Add(task);

        employee.OnboardingStatus = OnboardingRules.ComputeStatus(
            employee.OnboardingTasks);

        await _context.SaveChangesAsync();

        return StatusCode(
            StatusCodes.Status201Created,
            await BuildSummaryAsync(employeeId));
    }

    // PUT: api/employees/1/onboarding/5
    [HttpPut("{taskId:int}")]
    [Authorize(Policy = "HrOnly")]
    public async Task<IActionResult> UpdateTask(
        int employeeId,
        int taskId,
        OnboardingTaskUpsertRequest request)
    {
        var adminId = GetCurrentAdminId();

        if (adminId is null)
            return Unauthorized(new { message = "Invalid session." });

        var employee = await FindOwnedEmployeeWithTasksAsync(
            employeeId,
            adminId.Value);

        if (employee is null)
            return NotFound(new { message = "Employee not found." });

        var task = employee.OnboardingTasks
            .FirstOrDefault(t => t.OnboardingTaskId == taskId);

        if (task is null)
            return NotFound(new { message = "Onboarding task not found." });

        task.Title = request.Title.Trim();
        task.Category = request.Category.Trim();
        task.IsMandatory = request.IsMandatory;
        task.Notes = string.IsNullOrWhiteSpace(request.Notes)
            ? null
            : request.Notes.Trim();

        if (request.SortOrder.HasValue)
            task.SortOrder = request.SortOrder.Value;

        // Verification state is intentionally left untouched here;
        // it can only change through the verify endpoint.
        employee.OnboardingStatus = OnboardingRules.ComputeStatus(
            employee.OnboardingTasks);

        await _context.SaveChangesAsync();

        return Ok(await BuildSummaryAsync(employeeId));
    }

    // PUT: api/employees/1/onboarding/5/verify
    // The verifier and timestamp always come from the server/JWT.
    [HttpPut("{taskId:int}/verify")]
    [Authorize(Policy = "HrOnly")]
    public async Task<IActionResult> SetTaskVerified(
        int employeeId,
        int taskId,
        OnboardingVerifyRequest request)
    {
        var adminId = GetCurrentAdminId();

        if (adminId is null)
            return Unauthorized(new { message = "Invalid session." });

        var employee = await FindOwnedEmployeeWithTasksAsync(
            employeeId,
            adminId.Value);

        if (employee is null)
            return NotFound(new { message = "Employee not found." });

        var task = employee.OnboardingTasks
            .FirstOrDefault(t => t.OnboardingTaskId == taskId);

        if (task is null)
            return NotFound(new { message = "Onboarding task not found." });

        if (request.IsVerified)
        {
            task.IsVerified = true;
            task.VerifiedByAdminId = adminId.Value;
            task.VerifiedAt = DateTime.UtcNow;
        }
        else
        {
            // An Active employee must keep every mandatory task verified.
            if (task.IsMandatory &&
                employee.Status == OnboardingRules.StatusActive)
            {
                return BadRequest(new
                {
                    message = "This employee is Active. Change the employee status to Inactive before removing a mandatory verification."
                });
            }

            task.IsVerified = false;
            task.VerifiedByAdminId = null;
            task.VerifiedAt = null;
        }

        // Automatically activate the employee when all mandatory
        // onboarding tasks have been verified.
        var mandatoryTasks = employee.OnboardingTasks
            .Where(t => t.IsMandatory)
            .ToList();

        if (mandatoryTasks.Count > 0 &&
            mandatoryTasks.All(t => t.IsVerified))
        {
            employee.Status = OnboardingRules.StatusActive;
        }

        // Keep onboarding progress synchronized with the checklist.
        employee.OnboardingStatus = OnboardingRules.ComputeStatus(
            employee.OnboardingTasks);

        await _context.SaveChangesAsync();

        return Ok(await BuildSummaryAsync(employeeId));
    }

    // DELETE: api/employees/1/onboarding/5
    [HttpDelete("{taskId:int}")]
    [Authorize(Policy = "HrOnly")]
    public async Task<IActionResult> DeleteTask(int employeeId, int taskId)
    {
        var adminId = GetCurrentAdminId();

        if (adminId is null)
            return Unauthorized(new { message = "Invalid session." });

        var employee = await FindOwnedEmployeeWithTasksAsync(
            employeeId,
            adminId.Value);

        if (employee is null)
            return NotFound(new { message = "Employee not found." });

        var task = employee.OnboardingTasks
            .FirstOrDefault(t => t.OnboardingTaskId == taskId);

        if (task is null)
            return NotFound(new { message = "Onboarding task not found." });

        _context.OnboardingTasks.Remove(task);

        employee.OnboardingStatus = OnboardingRules.ComputeStatus(
            employee.OnboardingTasks.Where(t =>
                t.OnboardingTaskId != taskId));

        await _context.SaveChangesAsync();

        return Ok(await BuildSummaryAsync(employeeId));
    }

    private int? GetCurrentAdminId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var adminId) ? adminId : null;
    }

    private Task<Employee?> FindOwnedEmployeeWithTasksAsync(
        int employeeId,
        int adminId) =>
        _context.Employees
            .Include(e => e.OnboardingTasks)
            .FirstOrDefaultAsync(e =>
                e.EmployeeId == employeeId &&
                e.HrAdminId == adminId);

    private static int NextSortOrder(Employee employee) =>
        employee.OnboardingTasks.Count == 0
            ? 1
            : employee.OnboardingTasks.Max(t => t.SortOrder) + 1;

    private async Task<OnboardingSummaryDto> BuildSummaryAsync(int employeeId)
    {
        var tasks = await _context.OnboardingTasks
            .AsNoTracking()
            .Where(t => t.EmployeeId == employeeId)
            .OrderBy(t => t.SortOrder)
            .ThenBy(t => t.OnboardingTaskId)
            .Select(t => new OnboardingTaskDto
            {
                OnboardingTaskId = t.OnboardingTaskId,
                EmployeeId = t.EmployeeId,
                Title = t.Title,
                Category = t.Category,
                IsVerified = t.IsVerified,
                IsMandatory = t.IsMandatory,
                VerifiedByAdminId = t.VerifiedByAdminId,
                VerifiedByName = t.VerifiedByAdmin == null
                    ? null
                    : string.IsNullOrWhiteSpace(t.VerifiedByAdmin.FullName)
                        ? t.VerifiedByAdmin.Email
                        : t.VerifiedByAdmin.FullName,
                VerifiedAt = t.VerifiedAt,
                SortOrder = t.SortOrder,
                Notes = t.Notes,
                CreatedAt = t.CreatedAt
            })
            .ToListAsync();

        var status = await _context.Employees
            .AsNoTracking()
            .Where(e => e.EmployeeId == employeeId)
            .Select(e => e.OnboardingStatus)
            .FirstAsync();

        return new OnboardingSummaryDto
        {
            EmployeeId = employeeId,
            OnboardingStatus = status,
            TotalTasks = tasks.Count,
            VerifiedTasks = tasks.Count(t => t.IsVerified),
            MandatoryTasks = tasks.Count(t => t.IsMandatory),
            VerifiedMandatoryTasks = tasks.Count(
                t => t.IsMandatory && t.IsVerified),
            Tasks = tasks
        };
    }
}
