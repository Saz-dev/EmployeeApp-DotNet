namespace EmployeeApp.Application.Dtos;

/// <summary>Body for POST and PUT. PUT is a full replacement, so both share one shape.</summary>
public sealed record EmployeeRequest(
    string? FullName,
    string? Email,
    string? JobTitle,
    decimal Salary,
    DateOnly HireDate,
    int DepartmentId,
    string? PhoneNumber);

public sealed record EmployeeResponse(
    int Id,
    string FullName,
    string Email,
    string JobTitle,
    decimal Salary,
    DateOnly HireDate,
    string? PhoneNumber,
    int DepartmentId,
    string? DepartmentName);

public sealed record DepartmentRequest(string? Name, string? Location);

public sealed record DepartmentResponse(int Id, string Name, string? Location, int EmployeeCount);
