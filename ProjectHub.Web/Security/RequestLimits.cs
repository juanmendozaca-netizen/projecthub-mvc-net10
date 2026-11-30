using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace ProjectHub.Web.Security;

public static class RequestLimits
{
    // Inicio de sesión, registro y cambio de contraseña: por dirección IP.
    public const string Authentication = "authentication";

    // Guardado de tareas: por usuario, porque permite comprobar si un correo está registrado.
    public const string TaskWrites = "task-writes";

    public static IServiceCollection AddRequestLimits(this IServiceCollection services)
    {
        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                var httpContext = context.HttpContext;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    httpContext.Response.Headers.RetryAfter =
                        ((int)retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }

                httpContext.RequestServices.GetRequiredService<ILoggerFactory>()
                    .CreateLogger(typeof(RequestLimits))
                    .LogWarning("Límite de peticiones superado en {Path}.", httpContext.Request.Path);

                return ValueTask.CompletedTask;
            };

            options.AddPolicy(Authentication, httpContext => PerMinute(
                httpContext,
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
                "RateLimiting:AuthenticationPerMinute",
                defaultLimit: 20));

            options.AddPolicy(TaskWrites, httpContext => PerMinute(
                httpContext,
                httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonimo",
                "RateLimiting:TaskWritesPerMinute",
                defaultLimit: 30));
        });
    }

    private static RateLimitPartition<string> PerMinute(
        HttpContext httpContext,
        string partitionKey,
        string configurationKey,
        int defaultLimit)
    {
        return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = httpContext.RequestServices.GetRequiredService<IConfiguration>()
                .GetValue(configurationKey, defaultLimit),
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    }
}
