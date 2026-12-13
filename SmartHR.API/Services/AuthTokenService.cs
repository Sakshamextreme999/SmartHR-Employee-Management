using Microsoft.IdentityModel.Tokens;
using SmartHR.API.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SmartHR.API.Services;

/// <summary>
/// Issues the application's JWTs. Every token carries the account's current
/// TokenVersion so the validation pipeline can revoke previously issued
/// tokens after deactivation, password reset, or a self-service password
/// change.
/// </summary>
public class AuthTokenService
{
    public const string TokenVersionClaimType = "token_version";

    private readonly IConfiguration _configuration;

    public AuthTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_configuration["Jwt:Key"]) &&
        !string.IsNullOrWhiteSpace(_configuration["Jwt:Issuer"]) &&
        !string.IsNullOrWhiteSpace(_configuration["Jwt:Audience"]);

    public string? CreateToken(Admin admin)
    {
        if (!IsConfigured)
        {
            return null;
        }

        var securityKey = new SymmetricSecurityKey(
            Convert.FromBase64String(_configuration["Jwt:Key"]!));

        var credentials = new SigningCredentials(
            securityKey,
            SecurityAlgorithms.HmacSha256);

        var displayName = string.IsNullOrWhiteSpace(admin.FullName)
            ? admin.Email
            : admin.FullName;

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, admin.AdminId.ToString()),
            new Claim(ClaimTypes.Email, admin.Email),
            new Claim(ClaimTypes.Name, displayName),
            new Claim(ClaimTypes.Role, admin.Role),
            new Claim(TokenVersionClaimType,
                admin.TokenVersion.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
