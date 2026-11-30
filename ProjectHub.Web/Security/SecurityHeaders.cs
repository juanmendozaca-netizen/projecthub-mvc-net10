namespace ProjectHub.Web.Security;

public static class SecurityHeaders
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app, bool isDevelopment)
    {
        var contentSecurityPolicy = BuildContentSecurityPolicy(isDevelopment);

        return app.Use((context, next) =>
        {
            // Se añaden justo antes de responder para que no las borre el manejo de errores.
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "DENY";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

                // Las páginas de error para desarrolladores usan scripts en línea.
                if (!isDevelopment || context.Response.StatusCode < StatusCodes.Status500InternalServerError)
                {
                    headers.ContentSecurityPolicy = contentSecurityPolicy;
                }

                return Task.CompletedTask;
            });

            return next(context);
        });
    }

    private static string BuildContentSecurityPolicy(bool isDevelopment)
    {
        // En desarrollo, Visual Studio y "dotnet watch" inyectan scripts y conexiones locales.
        var localScripts = isDevelopment ? " http://localhost:*" : string.Empty;
        var localConnections = isDevelopment ? " http://localhost:* ws://localhost:* wss://localhost:*" : string.Empty;

        return string.Join("; ",
            "default-src 'self'",
            $"script-src 'self'{localScripts}",
            // Las barras de progreso usan el atributo style.
            "style-src 'self' 'unsafe-inline'",
            "img-src 'self' data:",
            $"connect-src 'self'{localConnections}",
            "object-src 'none'",
            "base-uri 'self'",
            "form-action 'self'",
            "frame-ancestors 'none'");
    }
}
