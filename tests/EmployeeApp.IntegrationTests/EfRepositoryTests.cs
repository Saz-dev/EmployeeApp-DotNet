using EmployeeApp.Application.Queries;
using EmployeeApp.Domain.Entities;
using EmployeeApp.Infrastructure.Data;
using EmployeeApp.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EmployeeApp.IntegrationTests;

/// <summary>EF Core behaviour against a real (in-memory SQLite) relational database created by the real migrations.</summary>
public sealed class EfRepositoryTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly List<string> _sql = new();
    private AppDbContext _db = null!;

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .LogTo(_sql.Add, new[] { Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.CommandExecuted }, LogLevel.Information)
            .Options;
        _db = new AppDbContext(options);
        await _db.Database.MigrateAsync();
        await DatabaseSeeder.SeedAsync(_db);
        _db.ChangeTracker.Clear();   // start each test with an empty change tracker, like a fresh request
        _sql.Clear();
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Query_PagesInTheDatabase_NotInMemory()
    {
        var (items, total) = await new EfEmployeeRepository(_db).QueryAsync(new EmployeeQuery(SortBy: EmployeeSortField.Salary, Descending: true, Page: 2, PageSize: 3));

        Assert.Equal(3, items.Count);
        Assert.Equal(10, total);
        Assert.Contains(_sql, s => s.Contains("LIMIT") && s.Contains("OFFSET") && s.Contains("ORDER BY"));   // paging is SQL
    }

    [Fact]
    public async Task Query_FilterBecomesWhereClause_WithParameters_NotStringConcatenation()
    {
        await new EfEmployeeRepository(_db).QueryAsync(new EmployeeQuery(DepartmentId: 1, Search: "x'; DROP TABLE Employees;--"));
        var select = _sql.First(s => s.Contains("WHERE"));
        Assert.Contains("@", select);                      // parameterised
        Assert.DoesNotContain("DROP TABLE", select);       // user text is never part of the SQL text
        Assert.Equal(10, await _db.Employees.CountAsync()); // and the table is intact
    }

    [Fact]
    public async Task Query_UsesOneJoinedSelect_PlusCount_NoNPlusOne()
    {
        await new EfEmployeeRepository(_db).QueryAsync(new EmployeeQuery());
        Assert.Equal(2, _sql.Count);                       // COUNT(*) + one SELECT ... JOIN Departments
        Assert.Contains(_sql, s => s.Contains("JOIN \"Departments\""));
    }

    [Fact]
    public async Task Query_IsNoTracking_ButGetById_IsTracked()
    {
        var repo = new EfEmployeeRepository(_db);
        await repo.QueryAsync(new EmployeeQuery());
        Assert.Empty(_db.ChangeTracker.Entries());         // read-only query: nothing tracked

        await repo.GetByIdAsync(1);
        Assert.NotEmpty(_db.ChangeTracker.Entries());      // update path needs tracking
    }

    [Fact]
    public async Task Update_PersistsChangesMadeToATrackedEntity()
    {
        var repo = new EfEmployeeRepository(_db);
        var e = (await repo.GetByIdAsync(1))!;
        e.UpdateDetails("Arun Changed", e.Email, e.JobTitle, e.Salary, e.HireDate, e.DepartmentId);
        await repo.SaveChangesAsync();

        _db.ChangeTracker.Clear();
        Assert.Equal("Arun Changed", (await repo.GetByIdAsync(1))!.FullName);
    }

    [Fact]
    public async Task Relationship_EmployeeKnowsItsDepartment_DepartmentCountsItsEmployees()
    {
        var (dept, count) = (await new EfDepartmentRepository(_db).GetByIdWithCountAsync(1))!.Value;
        Assert.Equal(("Engineering", 2), (dept.Name, count));
        Assert.Equal("Engineering", (await new EfEmployeeRepository(_db).GetByIdAsync(1))!.Department!.Name);
    }

    [Fact]
    public async Task DeletingADepartmentThatHasEmployees_IsRestricted()
    {
        var dept = await _db.Departments.FirstAsync(d => d.Name == "Engineering");
        _db.Departments.Remove(dept);
        await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
    }

    [Fact]
    public async Task UniqueEmailIndex_IsEnforcedByTheDatabase()
    {
        _db.Employees.Add(new Employee("Dup", "arun@example.com", "T", 1m, new DateOnly(2024, 1, 1), 1));
        await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
    }

    [Fact]
    public async Task Seeder_IsIdempotent()
    {
        await DatabaseSeeder.SeedAsync(_db);
        Assert.Equal(10, await _db.Employees.CountAsync());
        Assert.Equal(5, await _db.Departments.CountAsync());
    }

    [Fact]
    public async Task Salary_SortsNumerically_NotAsText()
    {
        var (items, _) = await new EfEmployeeRepository(_db).QueryAsync(new EmployeeQuery(SortBy: EmployeeSortField.Salary));
        Assert.Equal(48000m, items[0].Salary);
        Assert.Equal(120000m, items[^1].Salary);   // as text, "120000" would sort before "48000"
    }
}
