using System.ComponentModel.DataAnnotations;

namespace SmartHR.API.DTOs;

/// <summary>
/// Self-service password change. The new password is always supplied by the
/// signed-in user and must differ from the current one.
/// </summary>
public class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string NewPassword { get; set; } = string.Empty;
}
