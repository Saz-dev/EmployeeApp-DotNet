using EmployeeApp.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmployeeApp.Api.Middleware;

/// <summary>
/// Central place that turns exceptions into RFC 7807 ProblemDetails. Internal details (messages of unexpected
/// exceptions, stack traces) are logged server-side and never sent to the client.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IProblemDetailsService _problems;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IProblemDetailsService problems)
    {
        _logger = logger;
        _problems = problems;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        ProblemDetails problem;
        switch (exception)
        {
            case ValidationFailedException v:
                problem = new ValidationProblemDetails(v.Errors.ToDictionary(k => k.Key, k => k.Value))
                { Status = 400, Title = "One or more validation errors occurred." };
                break;
            case NotFoundException n:
                problem = new ProblemDetails { Status = 404, Title = "Resource not found.", Detail = n.Message };
                break;
            case ConflictException c:
                problem = new ProblemDetails { Status = 409, Title = "Conflict.", Detail = c.Message };
                break;
            case DbUpdateException:
                _logger.LogWarning(exception, "Database update conflict");
                problem = new ProblemDetails { Status = 409, Title = "Conflict.", Detail = "The change conflicts with existing data." };
                break;
            case OperationCanceledException when context.RequestAborted.IsCancellationRequested:
                context.Response.StatusCode = 499; // client closed the request; nothing to send
                return true;
            default:
                _logger.LogError(exception, "Unhandled exception");
                problem = new ProblemDetails { Status = 500, Title = "An unexpected error occurred." };
                break;
        }

        context.Response.StatusCode = problem.Status!.Value;
        var correlationId = context.Items[RequestLoggingMiddleware.CorrelationHeader];
        problem.Extensions["correlationId"] = correlationId;
        // UseExceptionHandler clears response headers before invoking us, so put the correlation header back.
        if (correlationId is string id) context.Response.Headers[RequestLoggingMiddleware.CorrelationHeader] = id;
        return await _problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem, Exception = null });
    }
}
