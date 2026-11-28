namespace EmployeeApp.Domain.Entities;

/// <summary>
/// Employee aggregate. State is encapsulated: it can only change through the constructor or
/// <see cref="UpdateDetails"/>, both of which enforce the invariants.
/// </summary>
public class Employee
{
    public const int NameMaxLength = 100;
    public const int EmailMaxLength = 200;
    public const int TitleMaxLength = 100;
    public const int PhoneMaxLength = 30;

    private Employee() { } // required by EF Core

    public Employee(string fullName, string email, string jobTitle, decimal salary,
                    DateOnly hireDate, int departmentId, string? phoneNumber = null)
    {
        UpdateDetails(fullName, email, jobTitle, salary, hireDate, departmentId, phoneNumber);
    }

    public int Id { get; set; }
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string JobTitle { get; private set; } = string.Empty;
    public decimal Salary { get; private set; }
    public DateOnly HireDate { get; private set; }

    /// <summary>Optional value: deliberately a nullable reference type.</summary>
    public string? PhoneNumber { get; private set; }

    public int DepartmentId { get; private set; }
    public Department? Department { get; set; }

    public void UpdateDetails(string fullName, string email, string jobTitle, decimal salary,
                              DateOnly hireDate, int departmentId, string? phoneNumber = null)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > NameMaxLength)
            throw new ArgumentException("Full name is required.", nameof(fullName));
        if (string.IsNullOrWhiteSpace(email) || email.Length > EmailMaxLength)
            throw new ArgumentException("Email is required.", nameof(email));
        if (string.IsNullOrWhiteSpace(jobTitle) || jobTitle.Length > TitleMaxLength)
            throw new ArgumentException("Job title is required.", nameof(jobTitle));
        if (salary < 0)
            throw new ArgumentOutOfRangeException(nameof(salary), "Salary cannot be negative.");

        FullName = fullName.Trim();
        Email = email.Trim().ToLowerInvariant();
        JobTitle = jobTitle.Trim();
        Salary = salary;
        HireDate = hireDate;
        DepartmentId = departmentId;
        PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
    }
}
