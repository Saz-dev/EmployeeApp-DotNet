using EmployeeApp.Application.Queries;
using EmployeeApp.Domain.Entities;

namespace EmployeeApp.Application.Interfaces;

public interface IEmployeeRepository
{
    /// <summary>Read-only query (no change tracking); filtering, sorting and paging happen in the store.</summary>
    Task<(IReadOnlyList<Employee> Items, int TotalCount)> QueryAsync(EmployeeQuery query, CancellationToken ct = default);
    Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken ct = default);
    Task<Employee?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, int? excludeId, CancellationToken ct = default);
    Task AddAsync(Employee employee, CancellationToken ct = default);
    /// <summary>Persists changes made to an entity returned by <see cref="GetByIdAsync"/>.</summary>
    Task SaveChangesAsync(CancellationToken ct = default);
    Task DeleteAsync(Employee employee, CancellationToken ct = default);
}

public interface IDepartmentRepository
{
    Task<IReadOnlyList<(Department Department, int EmployeeCount)>> GetAllWithCountsAsync(CancellationToken ct = default);
    Task<(Department Department, int EmployeeCount)?> GetByIdWithCountAsync(int id, CancellationToken ct = default);
    Task<bool> ExistsAsync(int id, CancellationToken ct = default);
    Task<bool> NameExistsAsync(string name, CancellationToken ct = default);
    Task AddAsync(Department department, CancellationToken ct = default);
}
