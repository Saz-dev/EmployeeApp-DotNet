using EmployeeApp.Application.Interfaces;
using EmployeeApp.Application.Linq;

namespace EmployeeApp.ConsoleApp;

/// <summary>
/// Day 3 LINQ exercise file: runs 11 queries over the in-memory employees and prints the results.
/// The query logic lives in <see cref="EmployeeAnalytics"/> (unit tested); input/expected output/complexity
/// for each query are documented in docs/week1/day03-linq.md.
/// </summary>
public static class LinqShowcase
{
    public static async Task RunAsync(IEmployeeRepository repository, TextWriter output, CancellationToken ct = default)
    {
        var employees = await repository.GetAllAsync(ct);
        var today = new DateOnly(2026, 1, 1); // fixed date => reproducible output

        output.WriteLine("Q1  Engineering (dept 1): " + string.Join(", ", EmployeeAnalytics.InDepartment(employees, 1).Select(e => e.FullName)));
        output.WriteLine("Q2  Earn >= 70,000 and hired before 2020: " + string.Join(", ", EmployeeAnalytics.EarningAtLeast(employees, 70_000m, new DateOnly(2020, 1, 1)).Select(e => e.FullName)));
        output.WriteLine("Q3  First 3 name/email pairs: " + string.Join("; ", EmployeeAnalytics.NameAndEmail(employees).Take(3).Select(x => $"{x.Name} <{x.Email}>")));
        output.WriteLine("Q4  Headcount by department: " + string.Join(", ", EmployeeAnalytics.HeadcountByDepartment(employees).Select(kv => $"{kv.Key}={kv.Value}")));
        output.WriteLine("Q5  Average salary by department: " + string.Join(", ", EmployeeAnalytics.AverageSalaryByDepartment(employees).Select(kv => $"{kv.Key}={kv.Value:N0}")));
        output.WriteLine("Q6  Oldest 3 hires: " + string.Join(", ", EmployeeAnalytics.OrderedByHireDate(employees).Take(3).Select(e => $"{e.FullName} ({e.HireDate:yyyy-MM-dd})")));
        output.WriteLine("Q7  Top 3 earners: " + string.Join(", ", EmployeeAnalytics.TopEarners(employees, 3).Select(e => $"{e.FullName} ({e.Salary:N0})")));
        output.WriteLine("Q8  Find 'priya nair': " + (EmployeeAnalytics.FindByName(employees, "priya nair")?.Email ?? "not found"));
        output.WriteLine("Q9  Payroll of departments with >= 2 people: " + string.Join(", ", EmployeeAnalytics.PayrollOfDepartmentsOver(employees, 2).Select(x => $"dept {x.DepartmentId}={x.Payroll:N0}")));
        output.WriteLine("Q10 Lookup by email (dictionary): " + EmployeeAnalytics.IndexByEmail(employees)["ARUN@example.com"].FullName);
        output.WriteLine("Q11 Anyone earns > 110,000? " + EmployeeAnalytics.AnyoneEarnsMoreThan(employees, 110_000m));
        output.WriteLine("Seniority (pattern matching): " + string.Join(", ", employees.Take(4).Select(e => $"{e.FullName}={e.SeniorityOn(today)}")));

        // Deferred execution demo: the query runs when enumerated, not when defined.
        var list = employees.ToList();
        var highEarners = list.Where(e => e.Salary > 100_000m); // nothing evaluated yet
        var before = highEarners.Count();
        list.Add(new Domain.Entities.Employee("Late Joiner", "late@example.com", "CTO", 200_000m, today, 1));
        output.WriteLine($"Deferred execution: count before add = {before}, after add = {highEarners.Count()}");
    }
}
