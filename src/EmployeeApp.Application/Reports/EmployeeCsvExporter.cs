using System.Globalization;
using EmployeeApp.Domain.Entities;

namespace EmployeeApp.Application.Reports;

/// <summary>
/// Day 4 async operation. Writes a CSV report to any TextWriter, honouring cancellation.
/// <paramref name="delayPerRow"/> models a slow sink (network/disk) so cancellation is observable;
/// it uses Task.Delay(…, ct), which never blocks a thread and throws when cancelled.
/// </summary>
public sealed class EmployeeCsvExporter
{
    public async Task<int> ExportAsync(IEnumerable<Employee> employees, TextWriter writer,
                                       TimeSpan delayPerRow = default, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(employees);
        ArgumentNullException.ThrowIfNull(writer);

        await writer.WriteLineAsync("Id,FullName,Email,JobTitle,Salary,HireDate");
        var written = 0;
        foreach (var e in employees)
        {
            ct.ThrowIfCancellationRequested();
            await writer.WriteLineAsync(string.Join(',',
                e.Id, Escape(e.FullName), Escape(e.Email), Escape(e.JobTitle),
                e.Salary.ToString(CultureInfo.InvariantCulture), e.HireDate.ToString("yyyy-MM-dd")));
            written++;
            if (delayPerRow > TimeSpan.Zero) await Task.Delay(delayPerRow, ct);
        }
        await writer.FlushAsync(ct);
        return written;
    }

    private static string Escape(string value) =>
        value.Contains(',') || value.Contains('"') ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
}
