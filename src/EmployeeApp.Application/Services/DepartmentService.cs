using EmployeeApp.Application.Dtos;
using EmployeeApp.Application.Exceptions;
using EmployeeApp.Application.Interfaces;
using EmployeeApp.Application.Validators;
using EmployeeApp.Domain.Entities;

namespace EmployeeApp.Application.Services;

public sealed class DepartmentService : IDepartmentService
{
    private readonly IDepartmentRepository _departments;

    public DepartmentService(IDepartmentRepository departments) => _departments = departments;

    public async Task<IReadOnlyList<DepartmentResponse>> GetAllAsync(CancellationToken ct = default)
        => (await _departments.GetAllWithCountsAsync(ct)).Select(x => ToResponse(x.Department, x.EmployeeCount)).ToList();

    public async Task<DepartmentResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var found = await _departments.GetByIdWithCountAsync(id, ct) ?? throw new NotFoundException("Department", id);
        return ToResponse(found.Department, found.EmployeeCount);
    }

    public async Task<DepartmentResponse> CreateAsync(DepartmentRequest request, CancellationToken ct = default)
    {
        var errors = DepartmentRequestValidator.Validate(request);
        if (errors.Count > 0) throw new ValidationFailedException(errors);
        if (await _departments.NameExistsAsync(request.Name!.Trim(), ct))
            throw new ConflictException($"Department '{request.Name.Trim()}' already exists.");

        var department = new Department(request.Name, request.Location);
        await _departments.AddAsync(department, ct);
        return ToResponse(department, 0);
    }

    private static DepartmentResponse ToResponse(Department d, int count) => new(d.Id, d.Name, d.Location, count);
}
