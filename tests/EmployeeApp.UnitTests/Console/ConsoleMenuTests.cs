using EmployeeApp.ConsoleApp;

namespace EmployeeApp.UnitTests.Console;

public class ConsoleMenuTests
{
    private static async Task<string> RunAsync(params string[] inputLines)
    {
        var f = new ServiceFixture();
        var output = new StringWriter();
        var menu = new ConsoleMenu(f.EmployeeService, f.DepartmentService, f.Employees,
                                   new StringReader(string.Join('\n', inputLines)), output);
        await menu.RunAsync();
        return output.ToString();
    }

    [Fact]
    public async Task List_ShowsAllTenEmployees()
    {
        var output = await RunAsync("1", "0");
        Assert.Contains("10 employee(s).", output);
        Assert.Contains("Karthik Raja", output);
    }

    [Fact]
    public async Task Search_ById_FindsEmployee_AndShowsMissingPhoneSafely()
    {
        var output = await RunAsync("2", "1", "2", "0");
        Assert.Contains("Found: #2 Priya Nair", output);
        Assert.Contains("phone: (none)", output);
    }

    [Fact]
    public async Task Search_NonNumericId_IsHandledWithoutCrashing()
    {
        var output = await RunAsync("2", "1", "abc", "0");
        Assert.Contains("That is not a valid number.", output);
        Assert.Contains("Goodbye.", output);
    }

    [Fact]
    public async Task Search_UnknownId_ReportsNotFound() =>
        Assert.Contains("No employee with ID 999.", await RunAsync("2", "1", "999", "0"));

    [Fact]
    public async Task Search_ByText_ReturnsMatches() =>
        Assert.Contains("#7 Vijay Anand", await RunAsync("2", "2", "vijay", "0"));

    [Fact]
    public async Task Add_ValidInput_CreatesEmployeeAndRaisesEvent()
    {
        var output = await RunAsync("3", "Asha Rao", "asha@example.com", "Engineer", "55000", "2025-03-01", "1", "", "0");
        Assert.Contains("Added employee #11: Asha Rao (Engineering).", output);
        Assert.Contains("[event] EmployeeAdded raised for #11", output);
    }

    [Fact]
    public async Task Add_NonNumericSalary_AddsNothing()
    {
        var output = await RunAsync("3", "Asha Rao", "asha@example.com", "Engineer", "lots", "2025-03-01", "1", "", "1", "0");
        Assert.Contains("Invalid input", output);
        Assert.Contains("10 employee(s).", output);
    }

    [Fact]
    public async Task Add_DomainRuleViolation_ListsFieldErrors()
    {
        var output = await RunAsync("3", "", "bad", "Engineer", "-5", "2025-03-01", "1", "", "0");
        Assert.Contains("FullName: Full name is required.", output);
        Assert.Contains("Email: Email is not a valid address.", output);
        Assert.Contains("Salary: Salary cannot be negative.", output);
    }

    [Fact]
    public async Task UnknownMenuChoice_IsRejected_AndLoopContinues() =>
        Assert.Contains("'x' is not a valid option", await RunAsync("x", "0"));

    [Fact]
    public async Task LinqReport_PrintsAllQueries()
    {
        var output = await RunAsync("5", "0");
        Assert.Contains("Q11", output);
        Assert.Contains("Deferred execution: count before add = 1, after add = 2", output);
    }

    [Fact]
    public async Task Export_Cancelled_PrintsCancelledMessage()
    {
        var f = new ServiceFixture();
        var output = new StringWriter();
        var menu = new ConsoleMenu(f.EmployeeService, f.DepartmentService, f.Employees, new StringReader("6\n0"), output,
                                   exportDelayPerRow: TimeSpan.FromSeconds(30));
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        await menu.RunAsync(cts.Token);
        Assert.Contains("Export cancelled.", output.ToString());
    }
}
