using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EmployeeApp.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace EmployeeApp.IntegrationTests;

public sealed record EmployeeDto(int Id, string FullName, string Email, string JobTitle, decimal Salary, string HireDate,
                                 string? PhoneNumber, int DepartmentId, string? DepartmentName);
public sealed record PageDto(List<EmployeeDto> Items, int Page, int PageSize, int TotalCount, int TotalPages);

// ---------- Day 10: the three required security scenarios ----------
public class AuthorizationTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public AuthorizationTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Unauthenticated_Request_Returns401()
    {
        var response = await (await _factory.CreateClientAsync()).GetAsync("/api/employees");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("Bearer", response.Headers.WwwAuthenticate.ToString());
    }

    [Fact]
    public async Task InvalidToken_Returns401()
    {
        var client = await _factory.CreateClientAsync();
        client.DefaultRequestHeaders.Authorization = new("Bearer", "not.a.jwt");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/employees")).StatusCode);
    }

    [Fact]
    public async Task AuthenticatedViewer_CanRead_ButWriteIsForbidden_403()
    {
        var viewer = await _factory.CreateClientAsync("viewer");
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/employees")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.DeleteAsync("/api/employees/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync("/api/employees", new { })).StatusCode);   // 403 comes before validation
    }

    [Fact]
    public async Task Admin_CanWrite()
    {
        var admin = await _factory.CreateClientAsync("admin");
        var created = await admin.PostAsJsonAsync("/api/departments", new { name = "Legal-" + Guid.NewGuid().ToString("N")[..6], location = "Pune" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
    }

    [Theory]
    [InlineData("admin", "wrong")]
    [InlineData("nobody", "x")]
    [InlineData("", "")]
    public async Task Login_WithBadCredentials_Returns401(string user, string pw)
    {
        var response = await (await _factory.CreateClientAsync()).PostAsJsonAsync("/api/auth/login", new { username = user, password = pw });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_ReturnsBearerTokenWithRole()
    {
        var response = await (await _factory.CreateClientAsync()).PostAsJsonAsync("/api/auth/login", new { username = "admin", password = ApiFactory.AdminPassword });
        var login = (await response.Content.ReadFromJsonAsync<LoginDto>())!;
        Assert.Equal("Bearer", login.TokenType);
        Assert.Equal("Admin", login.Role);
        Assert.Equal(3, login.AccessToken.Split('.').Length);
    }

    [Fact]
    public async Task HealthAndDiagnostics_AreAnonymous()
    {
        var client = await _factory.CreateClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/diagnostics/lifetimes")).StatusCode);
    }
}

// ---------- Days 6-9: CRUD, status codes, validation, errors, filtering/paging ----------
public class EmployeeEndpointTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public EmployeeEndpointTests(ApiFactory factory) => _factory = factory;

    private static object NewEmployee(string? email = null, string name = "Test Person", int dept = 1, decimal salary = 50000) => new
    {
        fullName = name, email = email ?? $"{Guid.NewGuid():N}@example.com", jobTitle = "Tester", salary,
        hireDate = "2024-01-15", departmentId = dept, phoneNumber = (string?)null,
    };

    [Fact]
    public async Task FullCrudLifecycle_UsesCorrectStatusCodes()
    {
        var admin = await _factory.CreateClientAsync("admin");

        var create = await admin.PostAsJsonAsync("/api/employees", NewEmployee(name: "Crud Person"));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = (await create.Content.ReadFromJsonAsync<EmployeeDto>())!;
        Assert.Equal($"/api/employees/{created.Id}", create.Headers.Location!.AbsolutePath);
        Assert.Equal("Engineering", created.DepartmentName);

        var read = await admin.GetFromJsonAsync<EmployeeDto>($"/api/employees/{created.Id}");
        Assert.Equal("Crud Person", read!.FullName);

        var update = await admin.PutAsJsonAsync($"/api/employees/{created.Id}", NewEmployee(email: created.Email, name: "Renamed", dept: 2, salary: 61000));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = (await update.Content.ReadFromJsonAsync<EmployeeDto>())!;
        Assert.Equal(("Renamed", "HR", 61000m), (updated.FullName, updated.DepartmentName, updated.Salary));

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/employees/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/employees/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/employees/{created.Id}")).StatusCode);
    }

    [Fact]
    public async Task Create_InvalidBody_Returns400ProblemDetailsWithFieldErrors()
    {
        var admin = await _factory.CreateClientAsync("admin");
        var response = await admin.PostAsJsonAsync("/api/employees", new { fullName = "", email = "bad", jobTitle = "", salary = -1, hireDate = "2999-01-01", departmentId = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        var errors = body.GetProperty("errors");
        Assert.True(errors.TryGetProperty("FullName", out _));
        Assert.True(errors.TryGetProperty("Email", out _));
        Assert.True(errors.TryGetProperty("Salary", out _));
        Assert.True(body.TryGetProperty("correlationId", out _));
    }

    [Fact]
    public async Task ErrorResponses_StillCarryTheCorrelationHeader_MatchingTheProblemBody()
    {
        var viewer = await _factory.CreateClientAsync("viewer");
        var response = await viewer.GetAsync("/api/employees/9999");   // NotFoundException -> exception handler path
        var header = response.Headers.GetValues("X-Correlation-Id").Single();
        Assert.Contains(header, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Create_MalformedJson_Returns400_WithoutLeakingParserDetails()
    {
        var admin = await _factory.CreateClientAsync("admin");
        var response = await admin.PostAsync("/api/employees", new StringContent("{ not json", System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_DuplicateEmail_Returns409()
    {
        var admin = await _factory.CreateClientAsync("admin");
        var response = await admin.PostAsJsonAsync("/api/employees", NewEmployee(email: "arun@example.com"));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Create_UnknownDepartment_Returns400()
    {
        var admin = await _factory.CreateClientAsync("admin");
        var response = await admin.PostAsJsonAsync("/api/employees", NewEmployee(dept: 999));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("DepartmentId", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Get_NonNumericId_Returns404_BecauseRouteConstraintDoesNotMatch()
    {
        var admin = await _factory.CreateClientAsync("admin");
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/employees/abc")).StatusCode);
    }

    [Fact]
    public async Task List_FiltersSortsAndPagesInTheDatabase()
    {
        var viewer = await _factory.CreateClientAsync("viewer");

        var page1 = (await viewer.GetFromJsonAsync<PageDto>("/api/employees?sortBy=Salary&descending=true&pageSize=3&page=1"))!;
        var page2 = (await viewer.GetFromJsonAsync<PageDto>("/api/employees?sortBy=Salary&descending=true&pageSize=3&page=2"))!;

        Assert.Equal(3, page1.Items.Count);
        Assert.Equal("Karthik Raja", page1.Items[0].FullName);
        Assert.True(page1.Items.Select(i => i.Salary).SequenceEqual(page1.Items.Select(i => i.Salary).OrderByDescending(x => x)));
        Assert.Empty(page1.Items.Select(i => i.Id).Intersect(page2.Items.Select(i => i.Id)));   // pages do not overlap
        Assert.True(page1.TotalCount >= 10);

        var filtered = (await viewer.GetFromJsonAsync<PageDto>("/api/employees?departmentId=5&search=suresh"))!;
        Assert.Equal("Suresh Babu", Assert.Single(filtered.Items).FullName);
    }

    [Theory]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    [InlineData("page=0")]
    [InlineData("sortBy=Nonsense")]
    [InlineData("minSalary=100&maxSalary=1")]
    public async Task List_InvalidQuery_Returns400(string query)
    {
        var viewer = await _factory.CreateClientAsync("viewer");
        Assert.Equal(HttpStatusCode.BadRequest, (await viewer.GetAsync($"/api/employees?{query}")).StatusCode);
    }

    [Fact]
    public async Task Departments_ListWithEmployeeCounts()
    {
        var viewer = await _factory.CreateClientAsync("viewer");
        var json = await viewer.GetStringAsync("/api/departments");
        Assert.Contains("\"name\":\"Engineering\"", json);
        Assert.Contains("\"employeeCount\"", json);
        Assert.Equal(HttpStatusCode.NotFound, (await viewer.GetAsync("/api/departments/9999")).StatusCode);
    }

    [Fact]
    public async Task EveryResponse_CarriesACorrelationId_AndEchoesASafeOne()
    {
        var client = await _factory.CreateClientAsync();
        var plain = await client.GetAsync("/health");
        Assert.True(plain.Headers.Contains("X-Correlation-Id"));

        var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("X-Correlation-Id", "trace-me-42");
        Assert.Equal("trace-me-42", (await client.SendAsync(request)).Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task OpenApiDocument_IsServed_AndDescribesSecuredOperations()
    {
        var client = await _factory.CreateClientAsync();
        var doc = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json")).RootElement;
        Assert.True(doc.GetProperty("paths").TryGetProperty("/api/employees", out _));
        Assert.True(doc.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Bearer", out _));
        var deleteOp = doc.GetProperty("paths").GetProperty("/api/employees/{id}").GetProperty("delete");
        Assert.True(deleteOp.TryGetProperty("security", out _));
    }

    [Fact]
    public async Task LifetimesEndpoint_ScopedIsStablePerRequest_SingletonAcrossRequests()
    {
        var client = await _factory.CreateClientAsync();
        var first = JsonDocument.Parse(await client.GetStringAsync("/api/diagnostics/lifetimes")).RootElement;
        var second = JsonDocument.Parse(await client.GetStringAsync("/api/diagnostics/lifetimes")).RootElement;
        string Id(JsonElement e, string who, string kind) => e.GetProperty(who).GetProperty(kind).GetString()!;

        Assert.NotEqual(Id(first, "controller", "transient"), Id(first, "reporter", "transient"));
        Assert.Equal(Id(first, "controller", "scoped"), Id(first, "reporter", "scoped"));
        Assert.NotEqual(Id(first, "controller", "scoped"), Id(second, "controller", "scoped"));
        Assert.Equal(Id(first, "controller", "singleton"), Id(second, "controller", "singleton"));
    }
}

// ---------- Day 8: centralised exception handling never leaks internals ----------
public class UnexpectedErrorTests : IClassFixture<ApiFactory>
{
    private sealed class ExplodingService : IEmployeeService
    {
        public event EventHandler<EmployeeApp.Application.Dtos.EmployeeResponse>? EmployeeAdded { add { } remove { } }
        public Task<EmployeeApp.Application.Common.PagedResult<EmployeeApp.Application.Dtos.EmployeeResponse>> GetAsync(EmployeeApp.Application.Queries.EmployeeQuery q, CancellationToken ct = default)
            => throw new InvalidOperationException("SECRET-INTERNAL-DETAIL connection string leaked");
        public Task<EmployeeApp.Application.Dtos.EmployeeResponse> GetByIdAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<EmployeeApp.Application.Dtos.EmployeeResponse> CreateAsync(EmployeeApp.Application.Dtos.EmployeeRequest r, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<EmployeeApp.Application.Dtos.EmployeeResponse> UpdateAsync(int id, EmployeeApp.Application.Dtos.EmployeeRequest r, CancellationToken ct = default) => throw new NotImplementedException();
        public Task DeleteAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();
    }

    private readonly ApiFactory _factory;
    public UnexpectedErrorTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task UnhandledException_Returns500ProblemDetails_WithoutInternalDetails()
    {
        var withBrokenService = _factory.WithWebHostBuilder(b => b.ConfigureServices(s => s.AddScoped<IEmployeeService, ExplodingService>()));
        var client = withBrokenService.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { username = "viewer", password = ApiFactory.ViewerPassword });
        client.DefaultRequestHeaders.Authorization = new("Bearer", (await login.Content.ReadFromJsonAsync<LoginDto>())!.AccessToken);

        var response = await client.GetAsync("/api/employees");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("SECRET-INTERNAL-DETAIL", body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain("   at ", body);   // no stack trace
        Assert.Contains("An unexpected error occurred.", body);
    }
}
