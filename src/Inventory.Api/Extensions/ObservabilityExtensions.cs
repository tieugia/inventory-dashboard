using Inventory.Infrastructure.Observability;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

namespace Inventory.Api.Extensions;

internal static class ObservabilityExtensions
{
    public static WebApplicationBuilder AddObservability(this WebApplicationBuilder builder)
    {
        builder.Host.UseSerilog((context, loggerConfig) =>
            loggerConfig
                .ReadFrom.Configuration(context.Configuration)
                .Enrich.FromLogContext()
                .WriteTo.Console());

        var hasOtlpEndpoint = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);
        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("inventory-api"))
            .WithTracing(tracing =>
            {
                tracing.AddAspNetCoreInstrumentation(instrumentation =>
                    instrumentation.Filter = httpContext => !httpContext.Request.Path.StartsWithSegments("/metrics"));
                if (hasOtlpEndpoint) tracing.AddOtlpExporter();
            })
            .WithMetrics(metrics =>
            {
                metrics.AddAspNetCoreInstrumentation()
                    .AddMeter(OpenTelemetryInventoryMetrics.MeterName)
                    .AddPrometheusExporter();
                if (hasOtlpEndpoint) metrics.AddOtlpExporter();
            });
        return builder;
    }
}
