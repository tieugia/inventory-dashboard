namespace Inventory.Api.Extensions;

internal static class CorsExtensions
{
    public const string PolicyName = "Frontends";

    public static IServiceCollection AddFrontendCors(this IServiceCollection services, IConfiguration configuration)
    {
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(corsOptions => corsOptions.AddPolicy(PolicyName, policy =>
        {
            if (allowedOrigins.Length > 0) policy.WithOrigins(allowedOrigins);
            policy.AllowAnyMethod()
                .WithHeaders("Content-Type", "If-Match", "X-User", "X-Request-Id", "Authorization")
                .WithExposedHeaders("ETag", "Location", "X-Trace-Id", "X-Request-Id");
        }));
        return services;
    }
}
