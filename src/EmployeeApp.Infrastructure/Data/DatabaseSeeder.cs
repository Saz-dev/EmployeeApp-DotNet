using Microsoft.EntityFrameworkCore;

namespace EmployeeApp.Infrastructure.Data;

public static class DatabaseSeeder
{
    /// <summary>Inserts the sample data only into an empty database.</summary>
    public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (await db.Departments.AnyAsync(ct)) return;
        db.Departments.AddRange(SeedData.Departments());
        await db.SaveChangesAsync(ct); // generates department ids 1..5
        db.Employees.AddRange(SeedData.Employees());
        await db.SaveChangesAsync(ct);
    }
}
