using EmployeeApp.Domain.Entities;

namespace EmployeeApp.UnitTests.Domain;

public class EmployeeEntityTests
{
    private static Employee Valid() => new("Asha Rao", "ASHA@Example.com ", "Engineer", 50_000m, new DateOnly(2024, 1, 1), 1);

    [Fact]
    public void Constructor_NormalisesEmailAndTrimsName()
    {
        var e = new Employee("  Asha Rao ", "ASHA@Example.com ", "Engineer", 1m, new DateOnly(2024, 1, 1), 1);
        Assert.Equal("asha@example.com", e.Email);
        Assert.Equal("Asha Rao", e.FullName);
    }

    [Fact]
    public void Constructor_BlankPhone_StoresNull()
    {
        var e = new Employee("A", "a@b.co", "T", 1m, new DateOnly(2024, 1, 1), 1, "   ");
        Assert.Null(e.PhoneNumber);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_BlankName_Throws(string name) =>
        Assert.Throws<ArgumentException>(() => new Employee(name, "a@b.co", "T", 1m, new DateOnly(2024, 1, 1), 1));

    [Fact]
    public void Constructor_NegativeSalary_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Employee("A", "a@b.co", "T", -0.01m, new DateOnly(2024, 1, 1), 1));

    [Fact]
    public void Constructor_ZeroSalary_IsAllowed_BoundaryValue() =>
        Assert.Equal(0m, new Employee("A", "a@b.co", "T", 0m, new DateOnly(2024, 1, 1), 1).Salary);

    [Fact]
    public void UpdateDetails_ReplacesState_AndKeepsInvariants()
    {
        var e = Valid();
        e.UpdateDetails("New Name", "new@b.co", "Lead", 99m, new DateOnly(2020, 5, 5), 2, "123");
        Assert.Equal(("New Name", "new@b.co", "Lead", 99m, 2, "123"), (e.FullName, e.Email, e.JobTitle, e.Salary, e.DepartmentId, e.PhoneNumber));
        Assert.Throws<ArgumentException>(() => e.UpdateDetails("", "x@y.z", "T", 1m, new DateOnly(2020, 1, 1), 1));
    }

    [Fact]
    public void Department_BlankName_Throws() => Assert.Throws<ArgumentException>(() => new Department(" "));
}
