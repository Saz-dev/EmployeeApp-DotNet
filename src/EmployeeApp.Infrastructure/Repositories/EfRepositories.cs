using EmployeeApp.Application.Common;
using EmployeeApp.Application.Interfaces;
using EmployeeApp.Application.Queries;
using EmployeeApp.Domain.Entities;
using EmployeeApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EmployeeApp.Infrastructure.Repositories;

public sealed class EfEmployeeRepository : IEmployeeRepository
{
    private readonly AppDbContext _db;
    public EfEmployeeRepository(AppDbContext db) => _db = db;

    public async Task<(IReadOnlyList<Employee> Items, int TotalCount)> QueryAsync(EmployeeQuery query, CancellationToken ct = default)
    {
        // AsNoTracking: read-only, so skip change-tracker bookkeeping.
        // Include: ONE joined query instead of N+1 lazy department lookups.
        var filtered = _db.Employees.AsNoTracking().ApplyFilterAndSort(query);
        var total = await filtered.CountAsync(ct);
        var items = await filtered.Include(e => e.Department)
                                  .Paginate(query.Page, query.PageSize)
                                  .ToListAsync(ct);
        return (items, total);
    }

    public async Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken ct = default) =>
        await _db.Employees.AsNoTracking().Include(e => e.Department).OrderBy(e => e.Id).ToListAsync(ct);

    // Tracked on purpose: the service mutates it and calls SaveChangesAsync.
    public Task<Employee?> GetByIdAsync(int id, CancellationToken ct = default) =>
        _db.Employees.Include(e => e.Department).FirstOrDefaultAsync(e => e.Id == id, ct);

    public Task<bool> EmailExistsAsync(string email, int? excludeId, CancellationToken ct = default) =>
        _db.Employees.AnyAsync(e => e.Email == email && (excludeId == null || e.Id != excludeId), ct);

    public async Task AddAsync(Employee employee, CancellationToken ct = default)
    {
        _db.Employees.Add(employee);
        await _db.SaveChangesAsync(ct);
    }

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);

    public async Task DeleteAsync(Employee employee, CancellationToken ct = default)
    {
        _db.Employees.Remove(employee);
        await _db.SaveChangesAsync(ct);
    }
}

public sealed class EfDepartmentRepository : IDepartmentRepository
{
    private readonly AppDbContext _db;
    public EfDepartmentRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<(Department Department, int EmployeeCount)>> GetAllWithCountsAsync(CancellationToken ct = default)
    {
        // Count is computed by the database (one query), not by loading employees.
        var rows = await _db.Departments.AsNoTracking().OrderBy(d => d.Name)
            .Select(d => new { Department = d, Count = d.Employees.Count })
            .ToListAsync(ct);
        return rows.Select(r => (r.Department, r.Count)).ToList();
    }

    public async Task<(Department Department, int EmployeeCount)?> GetByIdWithCountAsync(int id, CancellationToken ct = default)
    {
        var row = await _db.Departments.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new { Department = d, Count = d.Employees.Count })
            .FirstOrDefaultAsync(ct);
        return row is null ? null : (row.Department, row.Count);
    }

    public Task<bool> ExistsAsync(int id, CancellationToken ct = default) => _db.Departments.AnyAsync(d => d.Id == id, ct);
    public Task<bool> NameExistsAsync(string name, CancellationToken ct = default) => _db.Departments.AnyAsync(d => d.Name == name, ct);

    public async Task AddAsync(Department department, CancellationToken ct = default)
    {
        _db.Departments.Add(department);
        await _db.SaveChangesAsync(ct);
    }
}
