
using System.ComponentModel.DataAnnotations;

namespace SmartHR.API.DTOs;

/// <summary>
/// Safe projection of an HR account. Never includes the password hash.
/// </summary>
public class HrAccountDto
{
    public int AdminId { get; set; }

    public string Email { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Role { get; set; } = "HR";

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public int? CreatedByAdminId { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public bool MustChangePassword { get; set; }

    public int EmployeeCount { get; set; }
}

public class HrAccountCreateRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Optional. When omitted, the API generates a temporary password.
    /// </summary>
    [MinLength(8)]
    [MaxLength(128)]
    public string? Password { get; set; }

    public bool IsActive { get; set; } = true;
}

public class HrAccountUpdateRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;
}

public class HrAccountStatusRequest
{
    public bool IsActive { get; set; }

    /// <summary>
    /// Destination HR account ID when deactivating an HR
    /// who has assigned employees.
    /// </summary>
    public int? ReassignToHrAdminId { get; set; }
}

public class HrPasswordResetRequest
{
    /// <summary>
    /// Optional. When omitted, the API generates a temporary password.
    /// </summary>
    [MinLength(8)]
    [MaxLength(128)]
    public string? NewPassword { get; set; }
}

public class HrAccountCreatedDto : HrAccountDto
{
    /// <summary>
    /// Returned once when the API generated a password.
    /// Null when the SuperAdmin supplied the password.
    /// </summary>
    public string? TemporaryPassword { get; set; }
}

public class HrPasswordResetResultDto
{
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Returned once when the API generated a password.
    /// Null when the SuperAdmin supplied the password.
    /// </summary>
    public string? TemporaryPassword { get; set; }

    public bool MustChangePassword { get; set; } = true;
}
