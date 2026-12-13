using System.ComponentModel.DataAnnotations;

namespace SmartHR.API.DTOs;

/// <summary>
/// Safe onboarding task projection. Verification metadata is read-only and
/// exposes the verifying account by display name only.
/// </summary>
public class OnboardingTaskDto
{
    public int OnboardingTaskId { get; set; }

    public int EmployeeId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public bool IsVerified { get; set; }

    public bool IsMandatory { get; set; }

    public int? VerifiedByAdminId { get; set; }

    public string? VerifiedByName { get; set; }

    public DateTime? VerifiedAt { get; set; }

    public int SortOrder { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Employee onboarding checklist plus the derived employee status. Every
/// mutation returns this shape so the client has a single source of truth.
/// </summary>
public class OnboardingSummaryDto
{
    public int EmployeeId { get; set; }

    public string OnboardingStatus { get; set; } = "NotStarted";

    public int TotalTasks { get; set; }

    public int VerifiedTasks { get; set; }

    public int MandatoryTasks { get; set; }

    public int VerifiedMandatoryTasks { get; set; }

    public List<OnboardingTaskDto> Tasks { get; set; } = new();
}

/// <summary>
/// Task create/update payload. It intentionally has no employee, verification
/// or audit fields so those values can never be overposted.
/// </summary>
public class OnboardingTaskUpsertRequest
{
    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = string.Empty;

    public bool IsMandatory { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    [Range(1, int.MaxValue)]
    public int? SortOrder { get; set; }
}

/// <summary>
/// Verification toggle. The verifier and timestamp are always derived on
/// the server, never supplied by the client.
/// </summary>
public class OnboardingVerifyRequest
{
    public bool IsVerified { get; set; }
}
