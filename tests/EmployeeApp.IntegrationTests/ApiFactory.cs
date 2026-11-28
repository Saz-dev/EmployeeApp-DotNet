using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace EmployeeApp.IntegrationTests;

public sealed record LoginDto(string AccessToken, string TokenType, DateTimeOffset ExpiresAt, string Role);

/// <summary>
/// Boots the real API in-process against an isolated, throw-away in-memory SQLite database
/// (real migrations are applied and sample data seeded). Secrets are test-only values supplied via configuration.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string AdminPassword = "test-admin-pw";
    public const string ViewerPassword = "test-viewer-pw";

    private readonly SqliteConnection _keeper;   // keeps the shared in-memory database alive for the factory's lifetime
    private readonly string _connectionString = $"Data Source=file:it_{Guid.NewGuid():N}?mode=memory&cache=shared";

    public ApiFactory()
    {
        _keeper = new SqliteConnection(_connectionString);
        _keeper.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = _connectionString,
            ["Database:MigrateOnStartup"] = "true",
            ["Database:SeedSampleData"] = "true",
            ["Jwt:Key"] = "integration-test-signing-key-0123456789-abcdef",
            ["DemoUsers:AdminPassword"] = AdminPassword,
            ["DemoUsers:ViewerPassword"] = ViewerPassword,
        }));
    }

    public async Task<HttpClient> CreateClientAsync(string? username = null)
    {
        var client = CreateClient();
        if (username is null) return client;
        var password = username == "admin" ? AdminPassword : ViewerPassword;
        var response = await client.PostAsJsonAsync("/api/auth/login", new { username, password });
        response.EnsureSuccessStatusCode();
        var login = (await response.Content.ReadFromJsonAsync<LoginDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _keeper.Dispose();
    }
}
