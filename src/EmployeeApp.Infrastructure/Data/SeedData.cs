using EmployeeApp.Domain.Entities;

namespace EmployeeApp.Infrastructure;

/// <summary>Ten sample employees across five departments (department ids 1-5 follow insertion order).</summary>
public static class SeedData
{
    public static List<Department> Departments() => new()
    {
        new("Engineering", "Chennai"), new("HR", "Chennai"), new("Finance", "Bengaluru"),
        new("Marketing", "Mumbai"), new("Support", "Chennai"),
    };

    public static List<Employee> Employees() => new()
    {
        new("Arun Kumar",    "arun@example.com",    "Software Engineer", 85000m,  new(2021, 3, 15), 1, "+91-90000-00001"),
        new("Priya Nair",    "priya@example.com",   "HR Manager",        72000m,  new(2019, 7, 1),  2),
        new("Rahul Verma",   "rahul@example.com",   "Accountant",        64000m,  new(2022, 1, 10), 3),
        new("Divya Menon",   "divya@example.com",   "Marketing Lead",    78000m,  new(2020, 11, 23),4, "+91-90000-00004"),
        new("Karthik Raja",  "karthik@example.com", "Senior Engineer",   120000m, new(2017, 5, 5),  1),
        new("Meena Iyer",    "meena@example.com",   "Support Analyst",   48000m,  new(2024, 2, 19), 5),
        new("Vijay Anand",   "vijay@example.com",   "Finance Manager",   98000m,  new(2016, 9, 12), 3),
        new("Anitha Raj",    "anitha@example.com",  "Recruiter",         52000m,  new(2023, 6, 30), 2),
        new("Suresh Babu",   "suresh@example.com",  "Support Lead",      67000m,  new(2018, 4, 2),  5),
        new("Nisha Thomas",  "nisha@example.com",   "Content Marketer",  58000m,  new(2023, 10, 9), 4),
    };
}
