
using System.ComponentModel.DataAnnotations;

namespace SmartHR.API.Models;

public class Admin
{
    public int AdminId { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;
}
