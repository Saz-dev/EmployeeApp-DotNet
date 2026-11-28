using System.Diagnostics;
using System.Text.RegularExpressions;

namespace EmployeeApp.Api.Middleware;

/// <summary>
/// Logs request/response METADATA only: method, path, status, duration, size, correlation id.
/// Deliberately never logs: request/response bodies, the Authorization header, cookies, or query-string values
/// (they can carry tokens or personal data). Also stamps an X-Correlation-Id header on every response.
/// </summary>
public sealed partial class RequestLoggingMiddleware
{
    public const string CorrelationHeader = "X-Correlation-Id";

    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context);
        context.Items[CorrelationHeader] = correlationId;
        context.Response.Headers[CorrelationHeader] = correlationId; // set before the pipeline runs, so it is on every response

        using var scope = _logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId });
        var started = Stopwatch.GetTimestamp();
        try
        {
            await _next(context);
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            var status = context.Response.StatusCode;
            // An exception that escaped every handler reports 200 here; the exception handler normally sets 500 first.
            _logger.Log(status >= 500 ? LogLevel.Error : LogLevel.Information,
                "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs:0.0} ms (response length {ResponseLength})",
                context.Request.Method, context.Request.Path.Value, status, elapsed, context.Response.ContentLength);
        }
    }

    /// <summary>Accepts a caller-supplied id only if it is short and harmless (prevents log injection).</summary>
    private static string ResolveCorrelationId(HttpContext context)
    {
        var supplied = context.Request.Headers[CorrelationHeader].FirstOrDefault();
        return supplied is { Length: > 0 and <= 64 } && SafeId().IsMatch(supplied) ? supplied : Guid.NewGuid().ToString("N");
    }

    [GeneratedRegex("^[A-Za-z0-9._-]+$")]
    private static partial Regex SafeId();
}
