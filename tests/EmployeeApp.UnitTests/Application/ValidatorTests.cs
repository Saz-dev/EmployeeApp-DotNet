using EmployeeApp.Application.Dtos;
using EmployeeApp.Application.Validators;

namespace EmployeeApp.UnitTests.Application;

public class ValidatorTests
{
    private static readonly DateOnly Today = new(2026, 1, 1);
    private static EmployeeRequest Good() => new("Asha Rao", "asha@example.com", "Engineer", 50_000m, new DateOnly(2024, 1, 1), 1, null);

    [Fact]
    public void ValidRequest_HasNoErrors() => Assert.Empty(EmployeeRequestValidator.Validate(Good(), Today));

    [Fact]
    public void InvalidRequest_ReportsEveryProblemAtOnce()
    {
        var bad = new EmployeeRequest("", "not-an-email", " ", -5m, Today.AddDays(1), 0, new string('9', 31));
        var errors = EmployeeRequestValidator.Validate(bad, Today);
        Assert.Equal(new[] { "DepartmentId", "Email", "FullName", "HireDate", "JobTitle", "PhoneNumber", "Salary" },
                     errors.Keys.OrderBy(k => k).ToArray());
    }

    [Theory]
    [InlineData("a@b.co", true)]
    [InlineData("first.last@company.org", true)]
    [InlineData("plainaddress", false)]
    [InlineData("a@b", false)]                    // no dot in domain
    [InlineData("Name <a@b.co>", false)]          // display-name form is rejected
    [InlineData("", false)]
    public void Email_Rules(string email, bool valid)
    {
        var errors = EmployeeRequestValidator.Validate(Good() with { Email = email }, Today);
        Assert.Equal(valid, !errors.ContainsKey("Email"));
    }

    [Fact]
    public void HireDate_Today_IsAllowed_ButTomorrowIsNot()
    {
        Assert.False(EmployeeRequestValidator.Validate(Good() with { HireDate = Today }, Today).ContainsKey("HireDate"));
        Assert.True(EmployeeRequestValidator.Validate(Good() with { HireDate = Today.AddDays(1) }, Today).ContainsKey("HireDate"));
    }

    [Fact]
    public void Name_AtMaxLength_IsAllowed_OneOverIsNot()
    {
        Assert.False(EmployeeRequestValidator.Validate(Good() with { FullName = new string('x', 100) }, Today).ContainsKey("FullName"));
        Assert.True(EmployeeRequestValidator.Validate(Good() with { FullName = new string('x', 101) }, Today).ContainsKey("FullName"));
    }

    [Fact]
    public void DepartmentRequest_RequiresName()
    {
        Assert.True(DepartmentRequestValidator.Validate(new DepartmentRequest(" ", null)).ContainsKey("Name"));
        Assert.Empty(DepartmentRequestValidator.Validate(new DepartmentRequest("Legal", null)));
    }
}
