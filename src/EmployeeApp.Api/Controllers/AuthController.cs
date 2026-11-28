using EmployeeApp.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeApp.Api.Controllers;

public sealed record LoginRequest(string? Username, string? Password);
public sealed record LoginResponse(string AccessToken, string TokenType, DateTimeOffset ExpiresAt, string Role);

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly IUserAuthenticator _authenticator;
    private readonly ITokenService _tokens;

    public AuthController(IUserAuthenticator authenticator, ITokenService tokens)
    {
        _authenticator = authenticator;
        _tokens = tokens;
    }

    /// <summary>Exchange credentials for a JWT bearer token. Authentication = "who are you?".</summary>
    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public IActionResult Login(LoginRequest request)
    {
        var user = string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrEmpty(request.Password)
            ? null
            : _authenticator.Validate(request.Username, request.Password);

        // Same response for unknown user and wrong password, so attackers cannot enumerate accounts.
        if (user is null) return Unauthorized(new ProblemDetails { Status = 401, Title = "Invalid username or password." });

        var (token, expires) = _tokens.CreateToken(user);
        return Ok(new LoginResponse(token, "Bearer", expires, user.Role));
    }
}
