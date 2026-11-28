using EmployeeApp.Application.Dtos;
using EmployeeApp.Application.Exceptions;
using EmployeeApp.Application.Queries;

namespace EmployeeApp.UnitTests.Application;

public class EmployeeServiceTests
{
    private readonly ServiceFixture _f = new();
    private static EmployeeRequest NewRequest(string email = "new.hire@example.com", int dept = 1) =>
        new("New Hire", email, "Engineer", 60_000m, new DateOnly(2025, 6, 1), dept, null);

    [Fact]
    public async Task Create_ValidRequest_PersistsAndReturnsDepartmentName()
    {
        var created = await _f.EmployeeService.CreateAsync(NewRequest());

        Assert.Equal(11, created.Id);
        Assert.Equal("Engineering", created.DepartmentName);
        Assert.Equal(created.Id, (await _f.EmployeeService.GetByIdAsync(11)).Id);
    }

    [Fact]
    public async Task Create_RaisesEmployeeAddedEvent()
    {
        EmployeeResponse? raised = null;
        _f.EmployeeService.EmployeeAdded += (_, e) => raised = e;
        await _f.EmployeeService.CreateAsync(NewRequest());
        Assert.Equal("New Hire", raised?.FullName);
    }

    [Fact]
    public async Task Create_InvalidRequest_ThrowsValidationWithFieldErrors_AndStoresNothing()
    {
        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _f.EmployeeService.CreateAsync(NewRequest() with { FullName = "", Salary = -1 }));
        Assert.Contains("FullName", ex.Errors.Keys);
        Assert.Contains("Salary", ex.Errors.Keys);
        Assert.Equal(10, _f.Store.Employees.Count);
    }

    [Fact]
    public async Task Create_UnknownDepartment_ThrowsValidationOnDepartmentId()
    {
        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() => _f.EmployeeService.CreateAsync(NewRequest(dept: 99)));
        Assert.Contains("DepartmentId", ex.Errors.Keys);
    }

    [Fact]
    public async Task Create_DuplicateEmail_IsCaseInsensitiveConflict() =>
        await Assert.ThrowsAsync<ConflictException>(() => _f.EmployeeService.CreateAsync(NewRequest("ARUN@example.com")));

    [Fact]
    public async Task Update_OwnEmailUnchanged_IsNotAConflict()
    {
        var updated = await _f.EmployeeService.UpdateAsync(1, NewRequest("arun@example.com") with { FullName = "Arun K" });
        Assert.Equal("Arun K", updated.FullName);
    }

    [Fact]
    public async Task Update_EmailOfAnotherEmployee_Conflicts() =>
        await Assert.ThrowsAsync<ConflictException>(() => _f.EmployeeService.UpdateAsync(1, NewRequest("priya@example.com")));

    [Fact]
    public async Task Update_MissingEmployee_ThrowsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() => _f.EmployeeService.UpdateAsync(999, NewRequest()));

    [Fact]
    public async Task Delete_RemovesEmployee_ThenGetThrowsNotFound()
    {
        await _f.EmployeeService.DeleteAsync(2);
        await Assert.ThrowsAsync<NotFoundException>(() => _f.EmployeeService.GetByIdAsync(2));
    }

    [Fact]
    public async Task Delete_Missing_ThrowsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() => _f.EmployeeService.DeleteAsync(999));

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task Get_InvalidPaging_ThrowsValidation(int page, int size) =>
        await Assert.ThrowsAsync<ValidationFailedException>(() => _f.EmployeeService.GetAsync(new EmployeeQuery(Page: page, PageSize: size)));

    [Fact]
    public async Task Get_MinSalaryAboveMax_ThrowsValidation() =>
        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _f.EmployeeService.GetAsync(new EmployeeQuery(MinSalary: 100m, MaxSalary: 50m)));

    [Fact]
    public async Task Get_FilterSortAndPage_WorksTogether()
    {
        // Engineering earners sorted by salary desc: Karthik (120k), Arun (85k)
        var page = await _f.EmployeeService.GetAsync(new EmployeeQuery(DepartmentId: 1, SortBy: EmployeeSortField.Salary, Descending: true, PageSize: 1));
        Assert.Equal(2, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal("Karthik Raja", Assert.Single(page.Items).FullName);
    }

    [Fact]
    public async Task Departments_CreateDuplicateName_Conflicts() =>
        await Assert.ThrowsAsync<ConflictException>(() => _f.DepartmentService.CreateAsync(new DepartmentRequest("engineering", null)));

    [Fact]
    public async Task Departments_ReportEmployeeCounts()
    {
        var eng = await _f.DepartmentService.GetByIdAsync(1);
        Assert.Equal(2, eng.EmployeeCount);
        await Assert.ThrowsAsync<NotFoundException>(() => _f.DepartmentService.GetByIdAsync(77));
    }
}
