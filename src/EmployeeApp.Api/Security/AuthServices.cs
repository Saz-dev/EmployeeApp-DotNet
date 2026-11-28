using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EmployeeApp.Api.Options;
using EmployeeApp.Application.Common;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EmployeeApp.Api.Security;

public sealed record AuthenticatedUser(string Username, string Role);

public interface IUserAuthenticator
{
    AuthenticatedUser? Validate(string username, string password);
}

/// <summary>Two demo accounts whose passwords are supplied by configuration (never hard-coded).</summary>
public sealed class ConfigUserAuthenticator : IUserAuthenticator
{
    private readonly DemoUsersOptions _options;
    public ConfigUserAuthenticator(IOptions<DemoUsersOptions> options) => _options = options.Value;

    public AuthenticatedUser? Validate(string username, string password)
    {
        var (expected, role) = username.ToLowerInvariant() switch
        {
            "admin" => (_options.AdminPassword, AuthRoles.Admin),
            "viewer" => (_options.ViewerPassword, AuthRoles.Viewer),
            _ => (null, string.Empty),
        };

        if (string.IsNullOrEmpty(expected)) return null; // unknown user or password not configured

        // Constant-time comparison of hashes avoids leaking length/prefix through timing.
        var a = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        var b = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
        return CryptographicOperations.FixedTimeEquals(a, b) ? new AuthenticatedUser(username.ToLowerInvariant(), role) : null;
    }
}

public interface ITokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateToken(AuthenticatedUser user);
}

public sealed class JwtTokenService : ITokenService
{
    private readonly JwtOptions _options;
    private readonly IClock _clock;

    public JwtTokenService(IOptions<JwtOptions> options, IClock clock)
    {
        _options = options.Value;
        _clock = clock;
    }

    public (string Token, DateTimeOffset ExpiresAt) CreateToken(AuthenticatedUser user)
    {
        // Claims are statements about the user that the API trusts because the token is signed.
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Username),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
        };
        var creds = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key)), SecurityAlgorithms.HmacSha256);
        var expires = _clock.UtcNow.AddMinutes(_options.ExpiryMinutes);

        var jwt = new JwtSecurityToken(_options.Issuer, _options.Audience, claims,
            notBefore: _clock.UtcNow.UtcDateTime, expires: expires.UtcDateTime, signingCredentials: creds);
        return (new JwtSecurityTokenHandler().WriteToken(jwt), expires);
    }
}
