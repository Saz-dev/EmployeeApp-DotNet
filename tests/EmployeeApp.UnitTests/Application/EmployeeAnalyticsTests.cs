using EmployeeApp.Application.Linq;
using EmployeeApp.Domain.Entities;
using EmployeeApp.Infrastructure;

namespace EmployeeApp.UnitTests.Application;

public class EmployeeAnalyticsTests
{
    private static List<Employee> Employees()
    {
        var list = SeedData.Employees();
        for (var i = 0; i < list.Count; i++) list[i].Id = i + 1;
        return list;
    }

    [Fact] public void InDepartment_FiltersByDepartment() =>
        Assert.Equal(new[] { "Arun Kumar", "Karthik Raja" }, EmployeeAnalytics.InDepartment(Employees(), 1).Select(e => e.FullName));

    [Fact] public void InDepartment_UnknownDepartment_IsEmpty() => Assert.Empty(EmployeeAnalytics.InDepartment(Employees(), 42));

    [Fact] public void EarningAtLeast_UsesBothConditions() =>
        Assert.Equal(new[] { "Priya Nair", "Karthik Raja", "Vijay Anand" },
            EmployeeAnalytics.EarningAtLeast(Employees(), 70_000m, new DateOnly(2020, 1, 1)).Select(e => e.FullName));

    [Fact] public void NameAndEmail_ProjectsOnlyTwoFields() =>
        Assert.Equal(("Arun Kumar", "arun@example.com"), EmployeeAnalytics.NameAndEmail(Employees())[0]);

    [Fact] public void HeadcountByDepartment_GroupsAndCounts()
    {
        var counts = EmployeeAnalytics.HeadcountByDepartment(Employees());
        Assert.Equal(new[] { 2, 2, 2, 2, 2 }, counts.OrderBy(k => k.Key).Select(k => k.Value));
    }

    [Fact] public void AverageSalaryByDepartment_IsCorrect() =>
        Assert.Equal(102_500m, EmployeeAnalytics.AverageSalaryByDepartment(Employees())[1]);

    [Fact] public void OrderedByHireDate_Ascending() =>
        Assert.Equal("Vijay Anand", EmployeeAnalytics.OrderedByHireDate(Employees())[0].FullName);

    [Fact] public void TopEarners_DescendingAndLimited() =>
        Assert.Equal(new[] { "Karthik Raja", "Vijay Anand", "Arun Kumar" }, EmployeeAnalytics.TopEarners(Employees(), 3).Select(e => e.FullName));

    [Fact] public void TopEarners_CountLargerThanData_ReturnsAll() => Assert.Equal(10, EmployeeAnalytics.TopEarners(Employees(), 99).Count);

    [Fact] public void FindByName_IgnoresCase_AndReturnsNullWhenMissing()
    {
        Assert.Equal("priya@example.com", EmployeeAnalytics.FindByName(Employees(), "PRIYA NAIR")?.Email);
        Assert.Null(EmployeeAnalytics.FindByName(Employees(), "Nobody"));
    }

    [Fact] public void PayrollOfDepartmentsOver_FiltersGroupsThenSorts()
    {
        var result = EmployeeAnalytics.PayrollOfDepartmentsOver(Employees(), 2);
        Assert.Equal((1, 205_000m), result[0]);                  // Engineering is the biggest payroll
        Assert.Equal(5, result.Count);
        Assert.Empty(EmployeeAnalytics.PayrollOfDepartmentsOver(Employees(), 3));
    }

    [Fact] public void IndexByEmail_IsCaseInsensitive() =>
        Assert.Equal("Arun Kumar", EmployeeAnalytics.IndexByEmail(Employees())["ARUN@EXAMPLE.COM"].FullName);

    [Fact] public void AnyoneEarnsMoreThan_Boundary_IsStrict() =>
        Assert.False(EmployeeAnalytics.AnyoneEarnsMoreThan(Employees(), 120_000m));

    [Fact] public void GroupInto_WorksForAnyType() =>
        Assert.Equal(2, EmployeeAnalytics.GroupInto(new[] { "a", "bb", "cc", "d" }, s => s.Length)[2].Count);

    [Theory]
    [InlineData("2025-06-01", SeniorityBand.New)]          // hired 2024-02-19 -> 1 year
    [InlineData("2027-06-01", SeniorityBand.Established)]  // 3 years
    [InlineData("2031-06-01", SeniorityBand.Veteran)]      // 7 years
    public void Seniority_PatternMatchingBands(string today, SeniorityBand expected)
    {
        var meena = Employees().Single(e => e.FullName == "Meena Iyer");
        Assert.Equal(expected, meena.SeniorityOn(DateOnly.Parse(today)));
    }

    [Fact] public void DeferredExecution_QueryReflectsLaterChanges()
    {
        var list = Employees();
        var query = list.Where(e => e.Salary > 100_000m);   // not executed yet
        Assert.Single(query);
        list.Add(new Employee("Rich", "rich@example.com", "CTO", 500_000m, new DateOnly(2025, 1, 1), 1));
        Assert.Equal(2, query.Count());
    }
}
