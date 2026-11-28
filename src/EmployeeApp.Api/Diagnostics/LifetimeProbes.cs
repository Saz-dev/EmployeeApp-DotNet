namespace EmployeeApp.Api.Diagnostics;

// One class registered under three interfaces, once per lifetime, so the instance id reveals the lifetime.
public interface ITransientOperation { Guid Id { get; } }
public interface IScopedOperation { Guid Id { get; } }
public interface ISingletonOperation { Guid Id { get; } }

public sealed class Operation : ITransientOperation, IScopedOperation, ISingletonOperation
{
    public Guid Id { get; } = Guid.NewGuid();
}

/// <summary>Transient helper that receives the same operations as the controller, to compare instances.</summary>
public sealed class LifetimeReporter
{
    public LifetimeReporter(ITransientOperation transient, IScopedOperation scoped, ISingletonOperation singleton)
    {
        Transient = transient.Id; Scoped = scoped.Id; Singleton = singleton.Id;
    }
    public Guid Transient { get; }
    public Guid Scoped { get; }
    public Guid Singleton { get; }
}
