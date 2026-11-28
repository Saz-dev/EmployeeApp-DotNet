using EmployeeApp.Application.Common;
using EmployeeApp.Application.Interfaces;
using EmployeeApp.Application.Queries;
using EmployeeApp.Domain.Entities;

namespace EmployeeApp.Infrastructure.Repositories;

/// <summary>Shared store so the two in-memory repositories see the same data (Week 1, no database).</summary>
public sealed class InMemoryStore
{
    public List<Employee> Employees { get; } = new();
    public List<Department> Departments { get; } = new();
    public int NextEmployeeId { get; set; } = 1;
    public int NextDepartmentId { get; set; } = 1;

    public static InMemoryStore CreateSeeded() => new InMemoryStore().Seed();

    public InMemoryStore Seed()
    {
        foreach (var d in SeedData.Departments()) { d.Id = NextDepartmentId++; Departments.Add(d); }
        foreach (var e in SeedData.Employees()) { e.Id = NextEmployeeId++; Link(e); Employees.Add(e); }
        return this;
    }

    internal void Link(Employee e) => e.Department = Departments.FirstOrDefault(d => d.Id == e.DepartmentId);
}

public sealed class InMemoryEmployeeRepository : IEmployeeRepository
{
    private readonly InMemoryStore _store;
    public InMemoryEmployeeRepository(InMemoryStore store) => _store = store;

    public Task<(IReadOnlyList<Employee> Items, int TotalCount)> QueryAsync(EmployeeQuery query, CancellationToken ct = default)
    {
        var filtered = _store.Employees.AsQueryable().ApplyFilterAndSort(query);
        var total = filtered.Count();
        IReadOnlyList<Employee> items = filtered.Paginate(query.Page, query.PageSize).ToList();
        return Task.FromResult((items, total));
    }

    public Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Employee>>(_store.Employees.OrderBy(e => e.Id).ToList());

    public Task<Employee?> GetByIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(_store.Employees.FirstOrDefault(e => e.Id == id));

    public Task<bool> EmailExistsAsync(string email, int? excludeId, CancellationToken ct = default) =>
        Task.FromResult(_store.Employees.Any(e => e.Email == email && (excludeId == null || e.Id != excludeId)));

    public Task AddAsync(Employee employee, CancellationToken ct = default)
    {
        employee.Id = _store.NextEmployeeId++;
        _store.Link(employee);
        _store.Employees.Add(employee);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var e in _store.Employees) _store.Link(e); // department may have changed
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Employee employee, CancellationToken ct = default)
    {
        _store.Employees.Remove(employee);
        return Task.CompletedTask;
    }
}

public sealed class InMemoryDepartmentRepository : IDepartmentRepository
{
    private readonly InMemoryStore _store;
    public InMemoryDepartmentRepository(InMemoryStore store) => _store = store;

    private int Count(Department d) => _store.Employees.Count(e => e.DepartmentId == d.Id);

    public Task<IReadOnlyList<(Department Department, int EmployeeCount)>> GetAllWithCountsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<(Department, int)>>(_store.Departments.OrderBy(d => d.Name).Select(d => (d, Count(d))).ToList());

    public Task<(Department Department, int EmployeeCount)?> GetByIdWithCountAsync(int id, CancellationToken ct = default)
    {
        var d = _store.Departments.FirstOrDefault(x => x.Id == id);
        return Task.FromResult<(Department, int)?>(d is null ? null : (d, Count(d)));
    }

    public Task<bool> ExistsAsync(int id, CancellationToken ct = default) => Task.FromResult(_store.Departments.Any(d => d.Id == id));
    public Task<bool> NameExistsAsync(string name, CancellationToken ct = default) =>
        Task.FromResult(_store.Departments.Any(d => d.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));

    public Task AddAsync(Department department, CancellationToken ct = default)
    {
        department.Id = _store.NextDepartmentId++;
        _store.Departments.Add(department);
        return Task.CompletedTask;
    }
}
