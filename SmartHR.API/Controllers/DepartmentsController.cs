
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SmartHR.API.Data;
using SmartHR.API.Models;

namespace SmartHR.API.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class DepartmentsController : ControllerBase
{
    private readonly AppDbContext _context;

    public DepartmentsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/Departments
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Department>>> GetDepartments()
    {
        var departments = await _context.Departments
            .ToListAsync();

        return Ok(departments);
    }

    // GET: api/Departments/1
    [HttpGet("{id}")]
    public async Task<ActionResult<Department>> GetDepartment(int id)
    {
        var department = await _context.Departments
            .FindAsync(id);

        if (department == null)
            return NotFound("Department not found.");

        return Ok(department);
    }

    // POST: api/Departments
    // Only HR can create departments.
    [HttpPost]
    [Authorize(Policy = "HrOnly")]
    public async Task<ActionResult<Department>> CreateDepartment(
        Department department)
    {
        _context.Departments.Add(department);

        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetDepartment),
            new { id = department.DepartmentId },
            department
        );
    }

    // PUT: api/Departments/1
    // Only HR can update departments.
    [HttpPut("{id}")]
    [Authorize(Policy = "HrOnly")]
    public async Task<IActionResult> UpdateDepartment(
        int id,
        Department department)
    {
        if (id != department.DepartmentId)
            return BadRequest("Department ID mismatch.");

        var existingDepartment =
            await _context.Departments.FindAsync(id);

        if (existingDepartment == null)
            return NotFound("Department not found.");

        existingDepartment.DepartmentName =
            department.DepartmentName;

        existingDepartment.Description =
            department.Description;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/Departments/1
    // Only HR can delete departments.
    [HttpDelete("{id}")]
    [Authorize(Policy = "HrOnly")]
    public async Task<IActionResult> DeleteDepartment(int id)
    {
        var department = await _context.Departments
            .FirstOrDefaultAsync(d => d.DepartmentId == id);

        if (department == null)
            return NotFound("Department not found.");

        // Check whether any employee is assigned to this department.
        var hasEmployees = await _context.Employees
            .AnyAsync(e => e.DepartmentId == id);

        // Prevent accidental deletion of employees through cascade delete.
        if (hasEmployees)
        {
            return Conflict(new
            {
                message = "Cannot delete this department because employees are assigned to it. Reassign those employees first."
            });
        }

        _context.Departments.Remove(department);

        await _context.SaveChangesAsync();

        return NoContent();
    }
}
