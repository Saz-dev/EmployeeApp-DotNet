namespace EmployeeApp.Domain.Entities;

/// <summary>A department that employs many employees (one-to-many with <see cref="Employee"/>).</summary>
public class Department
{
    public const int NameMaxLength = 100;

    private readonly List<Employee> _employees = new();

    private Department() { } // required by EF Core

    public Department(string name, string? location = null)
    {
        Rename(name);
        Location = location;
    }

    public int Id { get; set; }
    public string Name { get; private set; } = string.Empty;
    public string? Location { get; private set; }

    public IReadOnlyCollection<Employee> Employees => _employees;

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > NameMaxLength)
            throw new ArgumentException($"Department name is required and at most {NameMaxLength} characters.", nameof(name));
        Name = name.Trim();
    }
}
