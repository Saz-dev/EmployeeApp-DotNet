using EmployeeApp.Application.Common;
using EmployeeApp.Application.Queries;
using EmployeeApp.Infrastructure;

namespace EmployeeApp.UnitTests.Application;

public class QueryAndPagingTests
{
    private static IQueryable<EmployeeApp.Domain.Entities.Employee> Data()
    {
        var emps = SeedData.Employees();
        for (var i = 0; i < emps.Count; i++) emps[i].Id = i + 1;
        return emps.AsQueryable();
    }

    [Fact]
    public void Search_MatchesNameOrEmail_CaseInsensitively()
    {
        var names = Data().ApplyFilterAndSort(new EmployeeQuery(Search: "PRIYA")).Select(e => e.FullName).ToList();
        Assert.Equal(new[] { "Priya Nair" }, names);
    }

    [Fact]
    public void SalaryRange_IsInclusiveOnBothEnds()
    {
        var ids = Data().ApplyFilterAndSort(new EmployeeQuery(MinSalary: 48_000m, MaxSalary: 52_000m)).Select(e => e.FullName).ToList();
        Assert.Equal(new[] { "Anitha Raj", "Meena Iyer" }, ids);
    }

    [Fact]
    public void Sort_ByHireDateDescending_PutsNewestFirst()
    {
        var first = Data().ApplyFilterAndSort(new EmployeeQuery(SortBy: EmployeeSortField.HireDate, Descending: true)).First();
        Assert.Equal("Meena Iyer", first.FullName);
    }

    // ---- Regression tests for the Day 5 injected defect (Paginate skipped the first page) ----

    [Fact]
    public void Paginate_FirstPage_ReturnsTheFirstItems_Regression()
    {
        var page1 = Enumerable.Range(1, 25).Paginate(page: 1, pageSize: 10).ToList();
        Assert.Equal(Enumerable.Range(1, 10), page1);
    }

    [Fact]
    public void Paginate_MiddleAndLastPartialPage()
    {
        var all = Enumerable.Range(1, 25);
        Assert.Equal(Enumerable.Range(11, 10), all.Paginate(2, 10));
        Assert.Equal(Enumerable.Range(21, 5), all.Paginate(3, 10));
    }

    [Fact]
    public void Paginate_PageBeyondEnd_IsEmpty() => Assert.Empty(Enumerable.Range(1, 5).Paginate(2, 10));

    [Fact]
    public void Paginate_Queryable_UsesSameRules() =>
        Assert.Equal(new[] { 4, 5 }, new[] { 1, 2, 3, 4, 5 }.AsQueryable().Paginate(2, 3).ToArray());
}
