using Inventory.Api.Http;
using Inventory.Api.Middleware;
using Inventory.Infrastructure.Authentication;
using Microsoft.Net.Http.Headers;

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
                .WithHeaders(HeaderNames.ContentType, HeaderNames.Authorization, ETags.IfMatchHeader,
                    ActorAuthenticationHandler.Header, TraceIdMiddleware.RequestIdHeader)
                .WithExposedHeaders(HeaderNames.ETag, HeaderNames.Location,
                    TraceIdMiddleware.TraceHeader, TraceIdMiddleware.RequestIdHeader);
        }));
        return services;
    }
}
