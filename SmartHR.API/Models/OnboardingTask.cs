using System.ComponentModel.DataAnnotations;

namespace SmartHR.API.Models;

public class OnboardingTask
{
    public int OnboardingTaskId { get; set; }

    public int EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = string.Empty;

    public bool IsVerified { get; set; }

    /// <summary>
    /// Mandatory tasks must all be verified before the employee may be
    /// marked Active, and drive the Completed onboarding status.
    /// </summary>
    public bool IsMandatory { get; set; }

    public int? VerifiedByAdminId { get; set; }

    public Admin? VerifiedByAdmin { get; set; }

    public DateTime? VerifiedAt { get; set; }

    public int SortOrder { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
