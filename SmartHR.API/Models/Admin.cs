using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SmartHR.API.Models;

public class Admin
{
    public int AdminId { get; set; }

    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Defense in depth: the hash must never be serialized, even if the
    /// entity is returned accidentally by a future projection.
    /// </summary>
    [Required]
    [JsonIgnore]
    public string PasswordHash { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? FullName { get; set; }

    [Required]
    [MaxLength(20)]
    public string Role { get; set; } = Roles.SuperAdmin;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int? CreatedByAdminId { get; set; }

    public Admin? CreatedByAdmin { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public bool MustChangePassword { get; set; }

    /// <summary>
    /// Token revocation counter. Every issued JWT carries this value; a
    /// mismatch (after deactivation, password reset, or password change)
    /// invalidates all previously issued tokens for this account.
    /// </summary>
    public int TokenVersion { get; set; }
}
