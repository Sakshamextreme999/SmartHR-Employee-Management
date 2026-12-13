
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SmartHR.API.Data;
using SmartHR.API.DTOs;
using SmartHR.API.Models;
using SmartHR.API.Services;
using System.Linq.Expressions;
using System.Security.Claims;

namespace SmartHR.API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class EmployeesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public EmployeesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/employees
        // SuperAdmin sees every employee. HR sees only employees whose
        // HrAdminId matches the authenticated HR account.
        [HttpGet]
        public async Task<IActionResult> GetEmployees()
        {
            var query = _context.Employees.AsNoTracking();

            if (User.IsInRole(Roles.Hr))
            {
                var adminId = GetCurrentAdminId();

                if (adminId is null)
                    return Unauthorized(new { message = "Invalid session." });

                query = query.Where(e => e.HrAdminId == adminId);
            }
            else if (!User.IsInRole(Roles.SuperAdmin))
            {
                return Forbid();
            }

            var employees = await query
                .OrderBy(e => e.EmployeeId)
                .Select(ToDto)
                .ToListAsync();

            return Ok(employees);
        }

        // GET: api/employees/1
        // HR receives 404 for employees owned by another HR account so
        // the existence of those records is not exposed.
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetEmployee(int id)
        {
            var query = _context.Employees.AsNoTracking();

            if (User.IsInRole(Roles.Hr))
            {
                var adminId = GetCurrentAdminId();

                if (adminId is null)
                    return Unauthorized(new { message = "Invalid session." });

                query = query.Where(e => e.HrAdminId == adminId);
            }
            else if (!User.IsInRole(Roles.SuperAdmin))
            {
                return Forbid();
            }

            var employee = await query
                .Where(e => e.EmployeeId == id)
                .Select(ToDto)
                .FirstOrDefaultAsync();

            if (employee is null)
                return NotFound(new { message = "Employee not found." });

            return Ok(employee);
        }

        // POST: api/employees
        // Only HR can create employees. Ownership is taken from the JWT,
        // never from the request body. The standard onboarding checklist is
        // generated automatically; because its mandatory tasks start
        // unverified, a new employee always starts Inactive.
        [HttpPost]
        [Authorize(Policy = "HrOnly")]
        public async Task<IActionResult> CreateEmployee(
            EmployeeUpsertRequest request)
        {
            var adminId = GetCurrentAdminId();

            if (adminId is null)
                return Unauthorized(new { message = "Invalid session." });

            var validation = await ValidateReferencesAsync(request);

            if (validation is not null)
                return BadRequest(new { message = validation });

            var employee = new Employee
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email,
                Phone = request.Phone,
                Salary = request.Salary,
                // New hires always start Inactive: the standard checklist
                // contains unverified mandatory tasks, so the employee
                // cannot be Active until HR verifies them.
                Status = OnboardingRules.StatusInactive,
                DepartmentId = request.DepartmentId,
                JobTitle = request.JobTitle,
                EmploymentType = request.EmploymentType,
                HireDate = request.HireDate,
                OnboardingStatus = OnboardingRules.StatusInProgress,
                Address = request.Address,
                EmergencyContactName = request.EmergencyContactName,
                EmergencyContactPhone = request.EmergencyContactPhone,
                ManagerId = request.ManagerId,
                HrAdminId = adminId.Value,
                CreatedAt = DateTime.UtcNow
            };

            var sortOrder = 1;

            foreach (var template in OnboardingRules.StandardChecklist)
            {
                employee.OnboardingTasks.Add(new OnboardingTask
                {
                    Title = template.Title,
                    Category = template.Category,
                    IsMandatory = template.IsMandatory,
                    IsVerified = false,
                    SortOrder = sortOrder++,
                    CreatedAt = DateTime.UtcNow
                });
            }

            _context.Employees.Add(employee);
            await _context.SaveChangesAsync();

            var created = await _context.Employees
                .AsNoTracking()
                .Where(e => e.EmployeeId == employee.EmployeeId)
                .Select(ToDto)
                .FirstAsync();

            return CreatedAtAction(
                nameof(GetEmployee),
                new { id = employee.EmployeeId },
                created);
        }

        // PUT: api/employees/1
        // HR can update only its own employees. Ownership is never changed.
        [HttpPut("{id:int}")]
        [Authorize(Policy = "HrOnly")]
        public async Task<IActionResult> UpdateEmployee(
            int id,
            EmployeeUpsertRequest request)
        {
            var adminId = GetCurrentAdminId();

            if (adminId is null)
                return Unauthorized(new { message = "Invalid session." });

            var existingEmployee = await _context.Employees
                .FirstOrDefaultAsync(e =>
                    e.EmployeeId == id &&
                    e.HrAdminId == adminId);

            if (existingEmployee is null)
                return NotFound(new { message = "Employee not found." });

            var validation = await ValidateReferencesAsync(request);

            if (validation is not null)
                return BadRequest(new { message = validation });

            var requestedStatus = NormalizeStatus(
                request.Status,
                existingEmployee.Status);

            // Mandatory onboarding rule: an employee may only be marked
            // Active once every mandatory task is verified.
            if (requestedStatus == OnboardingRules.StatusActive)
            {
                var tasks = await _context.OnboardingTasks
                    .AsNoTracking()
                    .Where(t => t.EmployeeId == id)
                    .ToListAsync();

                if (!OnboardingRules.CanBeActive(tasks))
                {
                    return BadRequest(new
                    {
                        message = "This employee cannot be marked Active until all mandatory onboarding tasks are verified."
                    });
                }
            }

            existingEmployee.FirstName = request.FirstName;
            existingEmployee.LastName = request.LastName;
            existingEmployee.Email = request.Email;
            existingEmployee.Phone = request.Phone;
            existingEmployee.Salary = request.Salary;
            existingEmployee.Status = requestedStatus;
            existingEmployee.DepartmentId = request.DepartmentId;

            // Optional profile fields are applied only when supplied so the
            // existing UI (which posts only the core fields) cannot wipe
            // data that another client has already recorded.
            if (request.JobTitle is not null)
                existingEmployee.JobTitle = request.JobTitle;

            if (request.EmploymentType is not null)
                existingEmployee.EmploymentType = request.EmploymentType;

            if (request.HireDate.HasValue)
                existingEmployee.HireDate = request.HireDate;

            if (request.Address is not null)
                existingEmployee.Address = request.Address;

            if (request.EmergencyContactName is not null)
                existingEmployee.EmergencyContactName =
                    request.EmergencyContactName;

            if (request.EmergencyContactPhone is not null)
                existingEmployee.EmergencyContactPhone =
                    request.EmergencyContactPhone;

            if (request.ManagerId.HasValue)
            {
                if (request.ManagerId.Value == id)
                {
                    return BadRequest(new
                    {
                        message = "An employee cannot be their own manager."
                    });
                }

                existingEmployee.ManagerId = request.ManagerId.Value;
            }

            existingEmployee.UpdatedAt = DateTime.UtcNow;

            // HrAdminId, OnboardingStatus and CreatedAt are intentionally
            // left untouched. Ownership can only be set through the backfill
            // script or by creating the employee while authenticated as HR.

            await _context.SaveChangesAsync();

            var updated = await _context.Employees
                .AsNoTracking()
                .Where(e => e.EmployeeId == id)
                .Select(ToDto)
                .FirstAsync();

            return Ok(updated);
        }

        // DELETE: api/employees/1
        // HR can delete only its own employees.
        [HttpDelete("{id:int}")]
        [Authorize(Policy = "HrOnly")]
        public async Task<IActionResult> DeleteEmployee(int id)
        {
            var adminId = GetCurrentAdminId();

            if (adminId is null)
                return Unauthorized(new { message = "Invalid session." });

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e =>
                    e.EmployeeId == id &&
                    e.HrAdminId == adminId);

            if (employee is null)
                return NotFound(new { message = "Employee not found." });

            _context.Employees.Remove(employee);
            await _context.SaveChangesAsync();

            return Ok("Employee deleted successfully");
        }

        private int? GetCurrentAdminId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);

            return int.TryParse(value, out var adminId) ? adminId : null;
        }

        private static string NormalizeStatus(string? status, string fallback) =>
            string.IsNullOrWhiteSpace(status) ? fallback : status.Trim();

        /// <summary>
        /// Validates the request so bad input returns 400 instead of a
        /// database-level 500. Returns null when everything is valid.
        /// </summary>
        private async Task<string?> ValidateReferencesAsync(
            EmployeeUpsertRequest request)
        {
            var status = request.Status?.Trim();

            if (!string.IsNullOrEmpty(status) &&
                status != OnboardingRules.StatusActive &&
                status != OnboardingRules.StatusInactive)
            {
                return "Status must be Active or Inactive.";
            }

            var departmentExists = await _context.Departments
                .AnyAsync(d => d.DepartmentId == request.DepartmentId);

            if (!departmentExists)
                return "The selected department does not exist.";

            if (request.ManagerId.HasValue)
            {
                var managerExists = await _context.Employees
                    .AnyAsync(e => e.EmployeeId == request.ManagerId.Value);

                if (!managerExists)
                    return "The selected manager does not exist.";
            }

            return null;
        }

        private static readonly Expression<Func<Employee, EmployeeDto>> ToDto =
            e => new EmployeeDto
            {
                EmployeeId = e.EmployeeId,
                FirstName = e.FirstName,
                LastName = e.LastName,
                Email = e.Email,
                Phone = e.Phone,
                Salary = e.Salary,
                Status = e.Status,
                DepartmentId = e.DepartmentId,
                JobTitle = e.JobTitle,
                EmploymentType = e.EmploymentType,
                HireDate = e.HireDate,
                OnboardingStatus = e.OnboardingStatus,
                Address = e.Address,
                EmergencyContactName = e.EmergencyContactName,
                EmergencyContactPhone = e.EmergencyContactPhone,
                ManagerId = e.ManagerId,
                HrAdminId = e.HrAdminId,
                HrManagerName = e.HrAdmin == null
                    ? null
                    : string.IsNullOrWhiteSpace(e.HrAdmin.FullName)
                        ? e.HrAdmin.Email
                        : e.HrAdmin.FullName,
                CreatedAt = e.CreatedAt,
                UpdatedAt = e.UpdatedAt
            };
    }
}
