using EmployeeApp.Application.Reports;
using EmployeeApp.Domain.Entities;
using EmployeeApp.Infrastructure;

namespace EmployeeApp.UnitTests.Application;

public class EmployeeCsvExporterTests
{
    private static List<Employee> Employees() { var l = SeedData.Employees(); for (var i = 0; i < l.Count; i++) l[i].Id = i + 1; return l; }

    [Fact]
    public async Task Export_WritesHeaderAndOneLinePerEmployee()
    {
        var writer = new StringWriter();
        var count = await new EmployeeCsvExporter().ExportAsync(Employees(), writer);

        var lines = writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(10, count);
        Assert.Equal(11, lines.Length);
        Assert.Equal("1,Arun Kumar,arun@example.com,Software Engineer,85000,2021-03-15", lines[1]);
    }

    [Fact]
    public async Task Export_EscapesCommasAndQuotes()
    {
        var e = new Employee("Doe, \"J\"", "j@x.co", "Dev", 1m, new DateOnly(2024, 1, 1), 1) { Id = 1 };
        var writer = new StringWriter();
        await new EmployeeCsvExporter().ExportAsync(new[] { e }, writer);
        Assert.Contains("\"Doe, \"\"J\"\"\"", writer.ToString());
    }

    [Fact]
    public async Task Export_EmptySequence_WritesOnlyHeader()
    {
        var writer = new StringWriter();
        Assert.Equal(0, await new EmployeeCsvExporter().ExportAsync(Array.Empty<Employee>(), writer));
        Assert.Single(writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public async Task Export_AlreadyCancelled_ThrowsBeforeWritingAnyRow()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var writer = new StringWriter();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new EmployeeCsvExporter().ExportAsync(Employees(), writer, ct: cts.Token));
        Assert.DoesNotContain("Arun", writer.ToString());
    }

    [Fact]
    public async Task Export_CancelledWhileRunning_StopsEarly_WithoutBlockingThread()
    {
        using var cts = new CancellationTokenSource();
        var writer = new StringWriter();
        var task = new EmployeeCsvExporter().ExportAsync(Employees(), writer, TimeSpan.FromSeconds(30), cts.Token);

        cts.CancelAfter(TimeSpan.FromMilliseconds(50));   // would take 5 minutes without cancellation
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);

        Assert.True(task.IsCanceled);
        Assert.Single(writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Skip(1)); // header + first row only
    }

    [Fact]
    public async Task Export_NullArguments_Throw()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => new EmployeeCsvExporter().ExportAsync(null!, new StringWriter()));
        await Assert.ThrowsAsync<ArgumentNullException>(() => new EmployeeCsvExporter().ExportAsync(Employees(), null!));
    }
}
