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

    [MaxLength(120)]
    public string? JobTitle { get; set; }

    [MaxLength(30)]
    public string? EmploymentType { get; set; }

    public DateTime? HireDate { get; set; }

    [Required]
    [MaxLength(20)]
    public string OnboardingStatus { get; set; } = "NotStarted";

    [MaxLength(300)]
    public string? Address { get; set; }

    [MaxLength(150)]
    public string? EmergencyContactName { get; set; }

    [MaxLength(30)]
    public string? EmergencyContactPhone { get; set; }

    public int? ManagerId { get; set; }

    public Employee? Manager { get; set; }

    public ICollection<Employee> DirectReports { get; set; }
        = new List<Employee>();

    public int? HrAdminId { get; set; }

    public Admin? HrAdmin { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<OnboardingTask> OnboardingTasks { get; set; }
        = new List<OnboardingTask>();
}
