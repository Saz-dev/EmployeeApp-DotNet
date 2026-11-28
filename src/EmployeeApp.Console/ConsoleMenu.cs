using System.Globalization;
using EmployeeApp.Application.Dtos;
using EmployeeApp.Application.Exceptions;
using EmployeeApp.Application.Interfaces;
using EmployeeApp.Application.Queries;
using EmployeeApp.Application.Reports;

namespace EmployeeApp.ConsoleApp;

/// <summary>
/// Interactive menu. Input/output are injected (TextReader/TextWriter) so the whole flow can be unit tested
/// with StringReader/StringWriter instead of a real console.
/// </summary>
public sealed class ConsoleMenu
{
    private readonly IEmployeeService _employees;
    private readonly IDepartmentService _departments;
    private readonly IEmployeeRepository _repository;
    private readonly TextReader _in;
    private readonly TextWriter _out;
    private readonly TimeSpan _exportDelayPerRow;

    public ConsoleMenu(IEmployeeService employees, IDepartmentService departments, IEmployeeRepository repository,
                       TextReader input, TextWriter output, TimeSpan exportDelayPerRow = default)
    {
        _employees = employees;
        _departments = departments;
        _repository = repository;
        _in = input;
        _out = output;
        _exportDelayPerRow = exportDelayPerRow;
        _employees.EmployeeAdded += (_, e) => _out.WriteLine($"[event] EmployeeAdded raised for #{e.Id} {e.FullName}");
    }

    public async Task RunAsync(CancellationToken ct = default)
    {
        while (!ct.IsCancellationRequested)
        {
            _out.WriteLine();
            _out.WriteLine("=== Employee Management ===");
            _out.WriteLine("1) List employees   2) Search   3) Add employee   4) List departments");
            _out.WriteLine("5) LINQ report      6) Export CSV (async, Ctrl+C cancels)   0) Exit");
            _out.Write("Choose: ");

            var choice = _in.ReadLine();
            if (choice is null) return; // end of piped input
            try
            {
                switch (choice.Trim())
                {
                    case "1": await ListAsync(ct); break;
                    case "2": await SearchAsync(ct); break;
                    case "3": await AddAsync(ct); break;
                    case "4": await ListDepartmentsAsync(ct); break;
                    case "5": await LinqShowcase.RunAsync(_repository, _out, ct); break;
                    case "6": await ExportAsync(ct); break;
                    case "0": _out.WriteLine("Goodbye."); return;
                    default: _out.WriteLine($"'{choice}' is not a valid option. Enter a number from 0 to 6."); break;
                }
            }
            catch (ValidationFailedException ex)
            {
                _out.WriteLine("Could not save - please fix:");
                foreach (var (field, messages) in ex.Errors)
                    foreach (var m in messages) _out.WriteLine($"  - {field}: {m}");
            }
            catch (Exception ex) when (ex is ConflictException or NotFoundException)
            {
                _out.WriteLine($"Error: {ex.Message}");
            }
        }
    }

    private async Task ListAsync(CancellationToken ct)
    {
        var page = await _employees.GetAsync(new EmployeeQuery(PageSize: 100), ct);
        _out.WriteLine($"{"ID",-3} {"Name",-14} {"Department",-12} {"Title",-18} {"Salary",10}");
        foreach (var e in page.Items)
            _out.WriteLine($"{e.Id,-3} {e.FullName,-14} {e.DepartmentName,-12} {e.JobTitle,-18} {e.Salary,10:N0}");
        _out.WriteLine($"{page.TotalCount} employee(s).");
    }

    private async Task SearchAsync(CancellationToken ct)
    {
        _out.Write("Search by (1) ID or (2) name/email text: ");
        var mode = _in.ReadLine()?.Trim();
        if (mode == "1")
        {
            _out.Write("ID: ");
            // TryParse: bad input returns false instead of throwing FormatException.
            if (!int.TryParse(_in.ReadLine(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
            {
                _out.WriteLine("That is not a valid number.");
                return;
            }
            try
            {
                var e = await _employees.GetByIdAsync(id, ct);
                _out.WriteLine($"Found: #{e.Id} {e.FullName} <{e.Email}> {e.JobTitle}, {e.DepartmentName}, phone: {e.PhoneNumber ?? "(none)"}");
            }
            catch (NotFoundException) { _out.WriteLine($"No employee with ID {id}."); }
        }
        else if (mode == "2")
        {
            _out.Write("Text: ");
            var text = _in.ReadLine();
            var page = await _employees.GetAsync(new EmployeeQuery(Search: text, PageSize: 100), ct);
            if (page.Items.Count == 0) _out.WriteLine("No matches.");
            foreach (var e in page.Items) _out.WriteLine($"#{e.Id} {e.FullName} <{e.Email}> {e.DepartmentName}");
        }
        else _out.WriteLine("Enter 1 or 2.");
    }

    private async Task AddAsync(CancellationToken ct)
    {
        var name = Prompt("Full name: ");
        var email = Prompt("Email: ");
        var title = Prompt("Job title: ");
        _out.Write("Salary: ");
        var salaryOk = decimal.TryParse(_in.ReadLine(), NumberStyles.Number, CultureInfo.InvariantCulture, out var salary);
        _out.Write("Hire date (yyyy-MM-dd): ");
        var dateOk = DateOnly.TryParse(_in.ReadLine(), CultureInfo.InvariantCulture, out var hireDate);
        _out.Write("Department id: ");
        var deptOk = int.TryParse(_in.ReadLine(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var deptId);
        var phone = Prompt("Phone (optional, press Enter to skip): "); // string? : null/empty is allowed

        if (!salaryOk || !dateOk || !deptOk)
        {
            _out.WriteLine("Invalid input: salary, hire date and department id must be valid values. Nothing was added.");
            return;
        }

        var created = await _employees.CreateAsync(
            new EmployeeRequest(name, email, title, salary, hireDate, deptId, string.IsNullOrWhiteSpace(phone) ? null : phone), ct);
        _out.WriteLine($"Added employee #{created.Id}: {created.FullName} ({created.DepartmentName}).");
    }

    private async Task ListDepartmentsAsync(CancellationToken ct)
    {
        foreach (var d in await _departments.GetAllAsync(ct))
            _out.WriteLine($"{d.Id}) {d.Name} - {d.Location ?? "n/a"} - {d.EmployeeCount} employee(s)");
    }

    private async Task ExportAsync(CancellationToken ct)
    {
        var all = await _repository.GetAllAsync(ct);
        try
        {
            var count = await new EmployeeCsvExporter().ExportAsync(all, _out, _exportDelayPerRow, ct);
            _out.WriteLine($"Exported {count} row(s).");
        }
        catch (OperationCanceledException)
        {
            _out.WriteLine("Export cancelled.");
        }
    }

    private string Prompt(string text)
    {
        _out.Write(text);
        return _in.ReadLine() ?? string.Empty;
    }
}
