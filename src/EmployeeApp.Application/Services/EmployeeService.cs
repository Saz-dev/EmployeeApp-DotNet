using EmployeeApp.Application.Common;
using EmployeeApp.Application.Dtos;
using EmployeeApp.Application.Exceptions;
using EmployeeApp.Application.Interfaces;
using EmployeeApp.Application.Queries;
using EmployeeApp.Application.Validators;
using EmployeeApp.Domain.Entities;

namespace EmployeeApp.Application.Services;

/// <summary>Business rules for employees. Knows nothing about HTTP or EF Core.</summary>
public sealed class EmployeeService : IEmployeeService
{
    public const int MaxPageSize = 100;

    private readonly IEmployeeRepository _employees;
    private readonly IDepartmentRepository _departments;
    private readonly IClock _clock;

    public EmployeeService(IEmployeeRepository employees, IDepartmentRepository departments, IClock clock)
    {
        _employees = employees;
        _departments = departments;
        _clock = clock;
    }

    /// <summary>Raised after an employee is created (Day 3: events).</summary>
    public event EventHandler<EmployeeResponse>? EmployeeAdded;

    public async Task<PagedResult<EmployeeResponse>> GetAsync(EmployeeQuery query, CancellationToken ct = default)
    {
        var errors = new ErrorCollector();
        if (query.Page < 1) errors.Add(nameof(query.Page), "Page must be 1 or greater.");
        if (query.PageSize < 1 || query.PageSize > MaxPageSize) errors.Add(nameof(query.PageSize), $"Page size must be between 1 and {MaxPageSize}.");
        if (query.MinSalary > query.MaxSalary) errors.Add(nameof(query.MinSalary), "MinSalary cannot exceed MaxSalary.");
        if (errors.HasErrors) throw new ValidationFailedException(errors.ToDictionary());

        var (items, total) = await _employees.QueryAsync(query, ct);
        return new PagedResult<EmployeeResponse>(items.Select(ToResponse).ToList(), query.Page, query.PageSize, total);
    }

    public async Task<EmployeeResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var employee = await _employees.GetByIdAsync(id, ct) ?? throw new NotFoundException("Employee", id);
        return ToResponse(employee);
    }

    public async Task<EmployeeResponse> CreateAsync(EmployeeRequest request, CancellationToken ct = default)
    {
        await ValidateAsync(request, existingId: null, ct);

        var employee = new Employee(request.FullName!, request.Email!, request.JobTitle!, request.Salary,
                                    request.HireDate, request.DepartmentId, request.PhoneNumber);
        await _employees.AddAsync(employee, ct);

        var created = await _employees.GetByIdAsync(employee.Id, ct) ?? employee;
        var response = ToResponse(created);
        EmployeeAdded?.Invoke(this, response);
        return response;
    }

    public async Task<EmployeeResponse> UpdateAsync(int id, EmployeeRequest request, CancellationToken ct = default)
    {
        var employee = await _employees.GetByIdAsync(id, ct) ?? throw new NotFoundException("Employee", id);
        await ValidateAsync(request, existingId: id, ct);

        employee.UpdateDetails(request.FullName!, request.Email!, request.JobTitle!, request.Salary,
                               request.HireDate, request.DepartmentId, request.PhoneNumber);
        await _employees.SaveChangesAsync(ct);

        return ToResponse(await _employees.GetByIdAsync(id, ct) ?? employee);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var employee = await _employees.GetByIdAsync(id, ct) ?? throw new NotFoundException("Employee", id);
        await _employees.DeleteAsync(employee, ct);
    }

    private async Task ValidateAsync(EmployeeRequest request, int? existingId, CancellationToken ct)
    {
        var errors = EmployeeRequestValidator.Validate(request, _clock.Today)
            .ToDictionary(kv => kv.Key, kv => kv.Value.ToList());

        if (errors.Count > 0)
            throw new ValidationFailedException(errors.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray()));

        // Rules that need the store run only after cheap field validation passes.
        if (!await _departments.ExistsAsync(request.DepartmentId, ct))
            throw new ValidationFailedException(new Dictionary<string, string[]>
            {
                [nameof(request.DepartmentId)] = new[] { $"Department {request.DepartmentId} does not exist." }
            });

        if (await _employees.EmailExistsAsync(request.Email!.Trim().ToLowerInvariant(), existingId, ct))
            throw new ConflictException($"An employee with email '{request.Email.Trim().ToLowerInvariant()}' already exists.");
    }

    internal static EmployeeResponse ToResponse(Employee e) => new(
        e.Id, e.FullName, e.Email, e.JobTitle, e.Salary, e.HireDate, e.PhoneNumber, e.DepartmentId, e.Department?.Name);
}
