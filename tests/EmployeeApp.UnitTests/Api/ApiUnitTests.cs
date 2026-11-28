using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EmployeeApp.Api.Diagnostics;
using EmployeeApp.Api.Extensions;
using EmployeeApp.Api.Middleware;
using EmployeeApp.Api.Options;
using EmployeeApp.Api.Security;
using EmployeeApp.Application.Common;
using EmployeeApp.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EmployeeApp.UnitTests.Api;

/// <summary>Minimal logger that records formatted messages and scopes, so tests can assert what was (not) logged.</summary>
public sealed class CapturingLogger<T> : ILogger<T>
{
    public List<string> Messages { get; } = new();
    public List<object?> Scopes { get; } = new();
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull { Scopes.Add(state); return null; }
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel level, EventId id, TState state, Exception? ex, Func<TState, Exception?, string> formatter)
        => Messages.Add($"{level}: {formatter(state, ex)}");
}

public class RequestLoggingMiddlewareTests
{
    private static async Task<(DefaultHttpContext Ctx, CapturingLogger<RequestLoggingMiddleware> Log)> RunAsync(
        Action<DefaultHttpContext> arrange, int statusCode = 200)
    {
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();
        arrange(ctx);
        var log = new CapturingLogger<RequestLoggingMiddleware>();
        var middleware = new RequestLoggingMiddleware(c => { c.Response.StatusCode = statusCode; return c.Response.WriteAsync("secret-response-body"); }, log);
        await middleware.InvokeAsync(ctx);
        return (ctx, log);
    }

    [Fact]
    public async Task LogsMethodPathStatusAndDuration()
    {
        var (_, log) = await RunAsync(c => { c.Request.Method = "GET"; c.Request.Path = "/api/employees"; });
        var line = Assert.Single(log.Messages);
        Assert.Contains("GET /api/employees responded 200 in", line);
    }

    [Fact]
    public async Task NeverLogsAuthorizationHeader_QueryValues_OrBodies()
    {
        var (_, log) = await RunAsync(c =>
        {
            c.Request.Method = "POST";
            c.Request.Path = "/api/auth/login";
            c.Request.QueryString = new QueryString("?token=query-secret");
            c.Request.Headers.Authorization = "Bearer super-secret-jwt";
            c.Request.Body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("{\"password\":\"hunter2\"}"));
        });
        var all = string.Join('\n', log.Messages) + string.Join('\n', log.Scopes.Select(s => s?.ToString()));
        Assert.DoesNotContain("super-secret-jwt", all);
        Assert.DoesNotContain("query-secret", all);
        Assert.DoesNotContain("hunter2", all);
        Assert.DoesNotContain("secret-response-body", all);
    }

    [Fact]
    public async Task ServerErrors_AreLoggedAtErrorLevel() =>
        Assert.StartsWith("Error:", Assert.Single((await RunAsync(_ => { }, 500)).Log.Messages));

    [Fact]
    public async Task AddsCorrelationHeader_AndKeepsSafeIncomingValue()
    {
        var (ctx, _) = await RunAsync(c => c.Request.Headers[RequestLoggingMiddleware.CorrelationHeader] = "abc-123");
        Assert.Equal("abc-123", ctx.Response.Headers[RequestLoggingMiddleware.CorrelationHeader]);
    }

    [Fact]
    public async Task ReplacesUnsafeIncomingCorrelationId_PreventingLogInjection()
    {
        var (ctx, _) = await RunAsync(c => c.Request.Headers[RequestLoggingMiddleware.CorrelationHeader] = "x\r\nFAKE LOG LINE");
        var id = ctx.Response.Headers[RequestLoggingMiddleware.CorrelationHeader].ToString();
        Assert.DoesNotContain("FAKE", id);
        Assert.Equal(32, id.Length);
    }
}

public class DependencyInjectionTests
{
    private static ServiceProvider Build()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEmployeeAppServices();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = false });
    }

    [Fact]
    public void Singleton_IsSharedAcrossScopes_ScopedIsPerScope_TransientIsPerResolve()
    {
        using var provider = Build();
        using var scopeA = provider.CreateScope();
        using var scopeB = provider.CreateScope();

        Assert.Same(scopeA.ServiceProvider.GetRequiredService<ISingletonOperation>(), scopeB.ServiceProvider.GetRequiredService<ISingletonOperation>());
        Assert.Same(scopeA.ServiceProvider.GetRequiredService<IScopedOperation>(), scopeA.ServiceProvider.GetRequiredService<IScopedOperation>());
        Assert.NotSame(scopeA.ServiceProvider.GetRequiredService<IScopedOperation>(), scopeB.ServiceProvider.GetRequiredService<IScopedOperation>());
        Assert.NotSame(scopeA.ServiceProvider.GetRequiredService<ITransientOperation>(), scopeA.ServiceProvider.GetRequiredService<ITransientOperation>());
    }

    [Fact]
    public void TransientReporter_ReceivesTheScopedInstanceOfItsScope()
    {
        using var provider = Build();
        using var scope = provider.CreateScope();
        var reporter = scope.ServiceProvider.GetRequiredService<LifetimeReporter>();
        Assert.Equal(scope.ServiceProvider.GetRequiredService<IScopedOperation>().Id, reporter.Scoped);
    }

    [Fact]
    public void ResolvingScopedServiceFromRoot_IsRejected_ByScopeValidation()
    {
        using var provider = Build();
        // The guard against captive dependencies: a root (singleton-lifetime) provider may not hand out scoped services.
        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IScopedOperation>());
    }

    [Fact]
    public void Clock_IsRegisteredAsSingleton()
    {
        using var provider = Build();
        Assert.Same(provider.GetRequiredService<IClock>(), provider.GetRequiredService<IClock>());
    }
}

public class SecurityTests
{
    private static JwtOptions Jwt() => new() { Key = new string('k', 48), Issuer = "iss", Audience = "aud", ExpiryMinutes = 10 };

    [Fact]
    public void Token_ContainsSubjectRoleAndExpiry()
    {
        var clock = new FixedClock(new DateOnly(2026, 1, 1));
        var (token, expires) = new JwtTokenService(Microsoft.Extensions.Options.Options.Create(Jwt()), clock)
            .CreateToken(new AuthenticatedUser("admin", AuthRoles.Admin));

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal("admin", jwt.Subject);
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Admin" || c.Type == "role" && c.Value == "Admin");
        Assert.Equal(clock.UtcNow.AddMinutes(10), expires);
        Assert.Equal("iss", jwt.Issuer);
    }

    private static ConfigUserAuthenticator Auth(string? admin = "A-pass", string? viewer = "V-pass") =>
        new(Microsoft.Extensions.Options.Options.Create(new DemoUsersOptions { AdminPassword = admin, ViewerPassword = viewer }));

    [Theory]
    [InlineData("admin", "A-pass", "Admin")]
    [InlineData("ADMIN", "A-pass", "Admin")]
    [InlineData("viewer", "V-pass", "Viewer")]
    public void CorrectCredentials_YieldTheExpectedRole(string user, string pw, string role) =>
        Assert.Equal(role, Auth().Validate(user, pw)?.Role);

    [Theory]
    [InlineData("admin", "wrong")]
    [InlineData("admin", "")]
    [InlineData("nobody", "A-pass")]
    public void BadCredentials_AreRejected(string user, string pw) => Assert.Null(Auth().Validate(user, pw));

    [Fact]
    public void UserWithoutConfiguredPassword_CanNeverLogIn() => Assert.Null(Auth(admin: null).Validate("admin", ""));

    [Fact]
    public void JwtOptions_RejectShortKeys_AtStartupValidation()
    {
        var options = new JwtOptions { Key = "short" };
        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        var ok = System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
            options, new System.ComponentModel.DataAnnotations.ValidationContext(options), results, validateAllProperties: true);
        Assert.False(ok);
        Assert.Contains("at least 32", results.Single().ErrorMessage);
    }
}
