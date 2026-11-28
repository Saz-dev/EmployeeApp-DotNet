namespace EmployeeApp.Application.Exceptions;

/// <summary>Request failed validation. Carries field -> messages for a 400 response.</summary>
public class ValidationFailedException : Exception
{
    public ValidationFailedException(IReadOnlyDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.") => Errors = errors;

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}

public class NotFoundException : Exception
{
    public NotFoundException(string resource, object key) : base($"{resource} '{key}' was not found.") { }
}

public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}
