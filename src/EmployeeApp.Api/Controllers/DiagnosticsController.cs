using EmployeeApp.Api.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeApp.Api.Controllers;

[ApiController]
[Route("api/diagnostics")]
[AllowAnonymous]
public class DiagnosticsController : ControllerBase
{
    private readonly ITransientOperation _transient;
    private readonly IScopedOperation _scoped;
    private readonly ISingletonOperation _singleton;
    private readonly LifetimeReporter _reporter;

    public DiagnosticsController(ITransientOperation transient, IScopedOperation scoped,
                                 ISingletonOperation singleton, LifetimeReporter reporter)
    {
        _transient = transient; _scoped = scoped; _singleton = singleton; _reporter = reporter;
    }

    /// <summary>
    /// Shows DI lifetimes: the controller and the reporter each get operations injected.
    /// Transient ids differ; scoped ids match within a request but change per request; singleton never changes.
    /// </summary>
    [HttpGet("lifetimes")]
    public IActionResult Lifetimes() => Ok(new
    {
        controller = new { transient = _transient.Id, scoped = _scoped.Id, singleton = _singleton.Id },
        reporter = new { transient = _reporter.Transient, scoped = _reporter.Scoped, singleton = _reporter.Singleton },
    });

    [HttpGet("/health")]
    public IActionResult Health() => Ok(new { status = "Healthy" });
}
