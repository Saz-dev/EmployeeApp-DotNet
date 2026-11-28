using EmployeeApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeApp.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Department> Departments => Set<Department>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Department>(b =>
        {
            b.HasKey(d => d.Id);
            b.Property(d => d.Name).IsRequired().HasMaxLength(Department.NameMaxLength);
            b.Property(d => d.Location).HasMaxLength(100);
            b.HasIndex(d => d.Name).IsUnique();
            b.Navigation(d => d.Employees).UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasMany(d => d.Employees).WithOne(e => e.Department)
             .HasForeignKey(e => e.DepartmentId)
             .OnDelete(DeleteBehavior.Restrict); // cannot delete a department that still has employees
        });

        modelBuilder.Entity<Employee>(b =>
        {
            b.HasKey(e => e.Id);
            b.Property(e => e.FullName).IsRequired().HasMaxLength(Employee.NameMaxLength);
            b.Property(e => e.Email).IsRequired().HasMaxLength(Employee.EmailMaxLength);
            b.Property(e => e.JobTitle).IsRequired().HasMaxLength(Employee.TitleMaxLength);
            b.Property(e => e.PhoneNumber).HasMaxLength(Employee.PhoneMaxLength);
            // SQLite has no native decimal and cannot ORDER BY its default TEXT mapping, so store salary as REAL.
            // (On SQL Server/PostgreSQL drop this conversion and use HasPrecision(18, 2).)
            b.Property(e => e.Salary).HasConversion<double>();
            b.HasIndex(e => e.Email).IsUnique();
            b.HasIndex(e => e.DepartmentId);
        });
    }
}
