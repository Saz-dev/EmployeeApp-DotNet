using System.ComponentModel.DataAnnotations;

namespace EmployeeApp.Api.Options;

/// <summary>Bound from the "Jwt" section. <see cref="Key"/> is a secret: user-secrets or env var Jwt__Key, never appsettings.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required, MinLength(32, ErrorMessage = "Jwt:Key must be at least 32 characters. Set it with user-secrets or the Jwt__Key environment variable.")]
    public string Key { get; set; } = string.Empty;

    [Required] public string Issuer { get; set; } = "EmployeeApp";
    [Required] public string Audience { get; set; } = "EmployeeApp.Clients";
    [Range(1, 1440)] public int ExpiryMinutes { get; set; } = 30;
}

/// <summary>Demo credentials. Passwords come only from secrets/env (DemoUsers__AdminPassword ...); a user without a password cannot log in.</summary>
public sealed class DemoUsersOptions
{
    public const string SectionName = "DemoUsers";
    public string? AdminPassword { get; set; }
    public string? ViewerPassword { get; set; }
}
