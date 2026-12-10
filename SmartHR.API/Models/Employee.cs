
using System.ComponentModel.DataAnnotations;

namespace SmartHR.API.Models;

public class Employee
{
    public int EmployeeId { get; set; }

    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Phone { get; set; } = string.Empty;

    public decimal Salary { get; set; }

    public string Status { get; set; } = "Active";

    public int DepartmentId { get; set; }

    public Department? Department { get; set; }
}
