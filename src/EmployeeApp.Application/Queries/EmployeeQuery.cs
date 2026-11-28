using EmployeeApp.Domain.Entities;

namespace EmployeeApp.Application.Queries;

public enum EmployeeSortField { Name, Salary, HireDate }

/// <summary>Filter / sort / page options for the employee collection.</summary>
public sealed record EmployeeQuery(
    int? DepartmentId = null,
    string? Search = null,
    decimal? MinSalary = null,
    decimal? MaxSalary = null,
    EmployeeSortField SortBy = EmployeeSortField.Name,
    bool Descending = false,
    int Page = 1,
    int PageSize = 20);

public static class EmployeeQueryExtensions
{
    /// <summary>
    /// Filtering + sorting expressed over IQueryable, so against EF Core it is translated to SQL
    /// (WHERE / ORDER BY) and against in-memory lists it runs as LINQ-to-objects. Same rules, both stores.
    /// </summary>
    public static IQueryable<Employee> ApplyFilterAndSort(this IQueryable<Employee> source, EmployeeQuery q)
    {
        if (q.DepartmentId is int dept) source = source.Where(e => e.DepartmentId == dept);
        if (q.MinSalary is decimal min) source = source.Where(e => e.Salary >= min);
        if (q.MaxSalary is decimal max) source = source.Where(e => e.Salary <= max);
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim().ToLower();
            source = source.Where(e => e.FullName.ToLower().Contains(term) || e.Email.Contains(term));
        }

        return (q.SortBy, q.Descending) switch
        {
            (EmployeeSortField.Salary, false) => source.OrderBy(e => e.Salary).ThenBy(e => e.Id),
            (EmployeeSortField.Salary, true) => source.OrderByDescending(e => e.Salary).ThenBy(e => e.Id),
            (EmployeeSortField.HireDate, false) => source.OrderBy(e => e.HireDate).ThenBy(e => e.Id),
            (EmployeeSortField.HireDate, true) => source.OrderByDescending(e => e.HireDate).ThenBy(e => e.Id),
            (_, true) => source.OrderByDescending(e => e.FullName).ThenBy(e => e.Id),
            _ => source.OrderBy(e => e.FullName).ThenBy(e => e.Id),
        };
    }
}
