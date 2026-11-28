using EmployeeApp.Application.Common;
using EmployeeApp.Application.Dtos;
using EmployeeApp.Application.Queries;

namespace EmployeeApp.Application.Interfaces;

public interface IEmployeeService
{
    event EventHandler<EmployeeResponse>? EmployeeAdded;
    Task<PagedResult<EmployeeResponse>> GetAsync(EmployeeQuery query, CancellationToken ct = default);
    Task<EmployeeResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<EmployeeResponse> CreateAsync(EmployeeRequest request, CancellationToken ct = default);
    Task<EmployeeResponse> UpdateAsync(int id, EmployeeRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface IDepartmentService
{
    Task<IReadOnlyList<DepartmentResponse>> GetAllAsync(CancellationToken ct = default);
    Task<DepartmentResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<DepartmentResponse> CreateAsync(DepartmentRequest request, CancellationToken ct = default);
}
