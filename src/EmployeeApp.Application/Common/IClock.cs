namespace EmployeeApp.Application.Common;

/// <summary>Abstracts "now" so time-dependent logic is deterministic in tests (registered as Singleton).</summary>
public interface IClock
{
    DateOnly Today { get; }
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
