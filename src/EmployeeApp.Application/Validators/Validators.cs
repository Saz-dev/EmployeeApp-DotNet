using System.Net.Mail;
using EmployeeApp.Application.Dtos;
using EmployeeApp.Domain.Entities;

namespace EmployeeApp.Application.Validators;

/// <summary>Small hand-rolled validator: returns every problem at once, keyed by property name.</summary>
public sealed class ErrorCollector
{
    private readonly Dictionary<string, List<string>> _errors = new();
    public void Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var list)) _errors[field] = list = new();
        list.Add(message);
    }
    public IReadOnlyDictionary<string, string[]> ToDictionary() =>
        _errors.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray());
    public bool HasErrors => _errors.Count > 0;
}

public static class EmployeeRequestValidator
{
    public static IReadOnlyDictionary<string, string[]> Validate(EmployeeRequest r, DateOnly today)
    {
        var e = new ErrorCollector();

        if (string.IsNullOrWhiteSpace(r.FullName)) e.Add(nameof(r.FullName), "Full name is required.");
        else if (r.FullName.Length > Employee.NameMaxLength) e.Add(nameof(r.FullName), $"Full name must be at most {Employee.NameMaxLength} characters.");

        if (string.IsNullOrWhiteSpace(r.Email)) e.Add(nameof(r.Email), "Email is required.");
        else if (!IsValidEmail(r.Email)) e.Add(nameof(r.Email), "Email is not a valid address.");
        else if (r.Email.Length > Employee.EmailMaxLength) e.Add(nameof(r.Email), $"Email must be at most {Employee.EmailMaxLength} characters.");

        if (string.IsNullOrWhiteSpace(r.JobTitle)) e.Add(nameof(r.JobTitle), "Job title is required.");
        else if (r.JobTitle.Length > Employee.TitleMaxLength) e.Add(nameof(r.JobTitle), $"Job title must be at most {Employee.TitleMaxLength} characters.");

        if (r.Salary < 0) e.Add(nameof(r.Salary), "Salary cannot be negative.");
        if (r.HireDate > today) e.Add(nameof(r.HireDate), "Hire date cannot be in the future.");
        if (r.HireDate == default) e.Add(nameof(r.HireDate), "Hire date is required.");
        if (r.DepartmentId <= 0) e.Add(nameof(r.DepartmentId), "Department id must be a positive number.");
        if (r.PhoneNumber is { Length: > Employee.PhoneMaxLength }) e.Add(nameof(r.PhoneNumber), $"Phone number must be at most {Employee.PhoneMaxLength} characters.");

        return e.ToDictionary();
    }

    private static bool IsValidEmail(string value)
    {
        // MailAddress accepts "Name <a@b.c>"; require the parsed address to equal the input.
        return MailAddress.TryCreate(value, out var addr) && addr.Address == value.Trim() && value.Contains('.');
    }
}

public static class DepartmentRequestValidator
{
    public static IReadOnlyDictionary<string, string[]> Validate(DepartmentRequest r)
    {
        var e = new ErrorCollector();
        if (string.IsNullOrWhiteSpace(r.Name)) e.Add(nameof(r.Name), "Name is required.");
        else if (r.Name.Length > Department.NameMaxLength) e.Add(nameof(r.Name), $"Name must be at most {Department.NameMaxLength} characters.");
        return e.ToDictionary();
    }
}
