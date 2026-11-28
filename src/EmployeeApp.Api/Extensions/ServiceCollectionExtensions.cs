using System.Security.Claims;
using System.Text;
using EmployeeApp.Api.Diagnostics;
using EmployeeApp.Api.Middleware;
using EmployeeApp.Api.OpenApi;
using EmployeeApp.Api.Options;
using EmployeeApp.Api.Security;
using EmployeeApp.Application.Common;
using EmployeeApp.Application.Interfaces;
using EmployeeApp.Application.Services;
using EmployeeApp.Infrastructure.Data;
using EmployeeApp.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EmployeeApp.Api.Extensions;

/// <summary>Composition root: every registration and its lifetime lives here.</summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddEmployeeAppServices(this IServiceCollection services)
    {
        // SINGLETON: one instance for the app's life; stateless and thread-safe.
        services.AddSingleton<IClock, SystemClock>();

        // SCOPED: one instance per HTTP request; services and repositories share the request's DbContext.
        services.AddScoped<IEmployeeRepository, EfEmployeeRepository>();
        services.AddScoped<IDepartmentRepository, EfDepartmentRepository>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IDepartmentService, DepartmentService>();

        // Auth helpers: authenticator and token service are stateless -> singleton is safe (they only take singletons/options).
        services.AddSingleton<IUserAuthenticator, ConfigUserAuthenticator>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        // Lifetime demo (see /api/diagnostics/lifetimes). TRANSIENT: new instance every time it is requested.
        services.AddTransient<ITransientOperation, Operation>();
        services.AddScoped<IScopedOperation, Operation>();
        services.AddSingleton<ISingletonOperation, Operation>();
        services.AddTransient<LifetimeReporter>();

        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();
        return services;
    }

    public static IServiceCollection AddEmployeeAppDatabase(this IServiceCollection services)
    {
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var cs = config.GetConnectionString("Default") ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");
            options.UseSqlite(cs, b => b.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));
        });
        return services;
    }

    public static IServiceCollection AddEmployeeAppSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        // Options pattern: typed, validated at startup (a missing/short key fails fast with a clear message).
        services.AddOptions<JwtOptions>().Bind(configuration.GetSection(JwtOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<DemoUsersOptions>().Bind(configuration.GetSection(DemoUsersOptions.SectionName));

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        // Configure bearer options from IOptions<JwtOptions> so values are read lazily (works with env vars, user-secrets and test overrides).
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                var o = jwt.Value;
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true, ValidIssuer = o.Issuer,
                    ValidateAudience = true, ValidAudience = o.Audience,
                    ValidateLifetime = true, ClockSkew = TimeSpan.FromSeconds(30),
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(o.Key)),
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role,
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthPolicies.CanManage, p => p.RequireAuthenticatedUser().RequireRole(AuthRoles.Admin));
        return services;
    }

    public static IServiceCollection AddEmployeeAppOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(o =>
        {
            var transformer = new BearerSecurityTransformer();
            o.AddDocumentTransformer(transformer);
            o.AddOperationTransformer(transformer);
        });
        return services;
    }
}
