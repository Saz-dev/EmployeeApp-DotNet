using EmployeeApp.Application.Common;
using EmployeeApp.Application.Services;
using EmployeeApp.Infrastructure.Repositories;

namespace EmployeeApp.UnitTests;

/// <summary>Deterministic clock: tests never depend on the real date.</summary>
public sealed class FixedClock : IClock
{
    public FixedClock(DateOnly today) => Today = today;
    public DateOnly Today { get; }
    public DateTimeOffset UtcNow => new(Today.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}

/// <summary>Builds the real service over the in-memory repositories seeded with the 10 sample employees.</summary>
public sealed class ServiceFixture
{
    public static readonly DateOnly Today = new(2026, 1, 1);

    public ServiceFixture()
    {
        Store = InMemoryStore.CreateSeeded();
        Employees = new InMemoryEmployeeRepository(Store);
        Departments = new InMemoryDepartmentRepository(Store);
        EmployeeService = new EmployeeService(Employees, Departments, new FixedClock(Today));
        DepartmentService = new DepartmentService(Departments);
    }

    public InMemoryStore Store { get; }
    public InMemoryEmployeeRepository Employees { get; }
    public InMemoryDepartmentRepository Departments { get; }
    public EmployeeService EmployeeService { get; }
    public DepartmentService DepartmentService { get; }
}
