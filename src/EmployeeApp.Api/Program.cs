using EmployeeApp.Api.Extensions;
using EmployeeApp.Api.Middleware;
using EmployeeApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Configuration layering (later wins): appsettings.json -> appsettings.{Environment}.json -> user-secrets (Development) -> env vars.
builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddEmployeeAppServices();
builder.Services.AddEmployeeAppDatabase();
builder.Services.AddEmployeeAppSecurity(builder.Configuration);
builder.Services.AddEmployeeAppOpenApi();

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    if (app.Configuration.GetValue<bool>("Database:SeedSampleData")) await DatabaseSeeder.SeedAsync(db);
}

// MIDDLEWARE ORDER MATTERS - each component wraps the ones after it:
app.UseMiddleware<RequestLoggingMiddleware>();   // outermost: sees every request and the final status code
app.UseExceptionHandler();                       // converts exceptions from everything below into ProblemDetails
app.UseStatusCodePages();                        // gives bare 401/403/404 a ProblemDetails body
if (!app.Environment.IsDevelopment()) { app.UseHsts(); app.UseHttpsRedirection(); }
app.UseAuthentication();                         // who are you?  (must precede authorization)
app.UseAuthorization();                          // are you allowed?

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                            // /openapi/v1.json
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "EmployeeApp v1"));   // /swagger
}

app.MapControllers();
app.Run();

public partial class Program { }   // makes the entry point visible to WebApplicationFactory in integration tests
