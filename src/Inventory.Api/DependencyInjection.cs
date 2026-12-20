using System.Text.Json;
using System.Text.Json.Serialization;
using Inventory.Api.Extensions;
using Inventory.Api.Middleware;
using Serilog;

namespace Inventory.Api;

public static class DependencyInjection
{
    public static WebApplicationBuilder AddPresentation(this WebApplicationBuilder builder)
    {
        var services = builder.Services;

        services.ConfigureHttpJsonOptions(jsonOptions =>
            jsonOptions.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower)));
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddEndpoints(typeof(DependencyInjection).Assembly);
        services.AddFrontendCors(builder.Configuration);
        services.AddApiContract();
        builder.AddObservability();
        return builder;
    }

    public static WebApplication UsePresentation(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseMiddleware<TraceIdMiddleware>();
        app.UseSerilogRequestLogging();
        app.UseBundledDashboard();

        app.UseCors(CorsExtensions.PolicyName);
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapOpenApi();
        app.UseSwaggerUI(swaggerOptions =>
        {
            swaggerOptions.SwaggerEndpoint("/openapi/v1.json", "Aging Inventory API v1");
            swaggerOptions.RoutePrefix = "swagger";
        });

        app.MapEndpoints();
        app.MapHealthChecks("/health");
        app.MapPrometheusScrapingEndpoint("/metrics");
        return app;
    }
}
