using System.ComponentModel.DataAnnotations;

namespace SmartHR.API.DTOs;

/// <summary>
/// Safe employee projection. Ownership is read-only metadata and the HR
/// manager reference is exposed by name only, never as account details.
/// </summary>
public class EmployeeDto
{
    public int EmployeeId { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public decimal Salary { get; set; }

    public string Status { get; set; } = "Active";

    public int DepartmentId { get; set; }

    public string? JobTitle { get; set; }

    public string? EmploymentType { get; set; }

    public DateTime? HireDate { get; set; }

    public string OnboardingStatus { get; set; } = "NotStarted";

    public string? Address { get; set; }

    public string? EmergencyContactName { get; set; }

    public string? EmergencyContactPhone { get; set; }

    public int? ManagerId { get; set; }

    public int? HrAdminId { get; set; }

    public string? HrManagerName { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Employee create/update payload. It intentionally has no ownership,
/// role, id or onboarding fields so those values can never be overposted.
/// </summary>
public class EmployeeUpsertRequest
{
    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Phone { get; set; } = string.Empty;

    public decimal Salary { get; set; }

    public string Status { get; set; } = "Active";

    public int DepartmentId { get; set; }

    [MaxLength(120)]
    public string? JobTitle { get; set; }

    [MaxLength(30)]
    public string? EmploymentType { get; set; }

    public DateTime? HireDate { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    [MaxLength(150)]
    public string? EmergencyContactName { get; set; }

    [MaxLength(30)]
    public string? EmergencyContactPhone { get; set; }

    public int? ManagerId { get; set; }
}
