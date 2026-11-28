using EmployeeApp.Domain.Entities;

namespace EmployeeApp.Application.Linq;

public enum SeniorityBand { New, Established, Veteran }

public static class EmployeeExtensions
{
    /// <summary>Extension method (Day 3) + switch-expression pattern matching.</summary>
    public static SeniorityBand SeniorityOn(this Employee e, DateOnly today) =>
        ((today.DayNumber - e.HireDate.DayNumber) / 365) switch
        {
            < 2 => SeniorityBand.New,
            < 5 => SeniorityBand.Established,
            _ => SeniorityBand.Veteran,
        };
}

/// <summary>
/// Pure, unit-testable LINQ over in-memory employees. Each method is one of the Day 3 queries.
/// n = number of employees, d = number of departments.
/// </summary>
public static class EmployeeAnalytics
{
    // Q1 Where — O(n) time, O(k) space (k matches)
    public static IReadOnlyList<Employee> InDepartment(IEnumerable<Employee> employees, int departmentId) =>
        employees.Where(e => e.DepartmentId == departmentId).ToList();

    // Q2 Where with compound predicate — O(n), O(k)
    public static IReadOnlyList<Employee> EarningAtLeast(IEnumerable<Employee> employees, decimal minSalary, DateOnly hiredBefore) =>
        employees.Where(e => e.Salary >= minSalary && e.HireDate < hiredBefore).ToList();

    // Q3 Select (projection) — O(n), O(n)
    public static IReadOnlyList<(string Name, string Email)> NameAndEmail(IEnumerable<Employee> employees) =>
        employees.Select(e => (e.FullName, e.Email)).ToList();

    // Q4 GroupBy + Count — O(n) time (hash grouping), O(d) space
    public static IReadOnlyDictionary<int, int> HeadcountByDepartment(IEnumerable<Employee> employees) =>
        employees.GroupBy(e => e.DepartmentId).ToDictionary(g => g.Key, g => g.Count());

    // Q5 GroupBy + Average — O(n), O(d)
    public static IReadOnlyDictionary<int, decimal> AverageSalaryByDepartment(IEnumerable<Employee> employees) =>
        employees.GroupBy(e => e.DepartmentId).ToDictionary(g => g.Key, g => g.Average(e => e.Salary));

    // Q6 OrderBy ascending — O(n log n), O(n)
    public static IReadOnlyList<Employee> OrderedByHireDate(IEnumerable<Employee> employees) =>
        employees.OrderBy(e => e.HireDate).ThenBy(e => e.FullName).ToList();

    // Q7 OrderByDescending + Take — O(n log n) worst case (full sort), O(n)
    public static IReadOnlyList<Employee> TopEarners(IEnumerable<Employee> employees, int count) =>
        employees.OrderByDescending(e => e.Salary).ThenBy(e => e.FullName).Take(count).ToList();

    // Q8 Search: FirstOrDefault with case-insensitive match — O(n), O(1)
    public static Employee? FindByName(IEnumerable<Employee> employees, string name) =>
        employees.FirstOrDefault(e => e.FullName.Equals(name, StringComparison.OrdinalIgnoreCase));

    // Q9 Combined: Where + GroupBy + Select + OrderByDescending — O(n + d log d), O(d)
    public static IReadOnlyList<(int DepartmentId, decimal Payroll)> PayrollOfDepartmentsOver(
        IEnumerable<Employee> employees, int minHeadcount) =>
        employees.GroupBy(e => e.DepartmentId)
                 .Where(g => g.Count() >= minHeadcount)
                 .Select(g => (g.Key, g.Sum(e => e.Salary)))
                 .OrderByDescending(x => x.Item2)
                 .ToList();

    // Q10 Dictionary lookup — O(n) to build, O(1) per lookup afterwards
    public static IReadOnlyDictionary<string, Employee> IndexByEmail(IEnumerable<Employee> employees) =>
        employees.ToDictionary(e => e.Email, StringComparer.OrdinalIgnoreCase);

    // Q11 Aggregate: Any / Max — O(n), O(1)
    public static bool AnyoneEarnsMoreThan(IEnumerable<Employee> employees, decimal amount) =>
        employees.Any(e => e.Salary > amount);

    /// <summary>Generic helper (Day 3 generics + delegates): group any sequence by a key selector.</summary>
    public static IReadOnlyDictionary<TKey, List<T>> GroupInto<T, TKey>(IEnumerable<T> source, Func<T, TKey> keySelector)
        where TKey : notnull =>
        source.GroupBy(keySelector).ToDictionary(g => g.Key, g => g.ToList());
}
