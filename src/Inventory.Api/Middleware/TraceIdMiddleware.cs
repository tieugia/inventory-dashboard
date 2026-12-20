using System.Diagnostics;
using Serilog.Context;

namespace Inventory.Api.Middleware;

public sealed class TraceIdMiddleware(RequestDelegate next)
{
    public const string TraceHeader = "X-Trace-Id";
    public const string RequestIdHeader = "X-Request-Id";

    public async Task InvokeAsync(HttpContext httpContext)
    {
        var requestId = httpContext.Request.Headers[RequestIdHeader].ToString();
        var traceId = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;

        httpContext.Response.OnStarting(() =>
        {
            httpContext.Response.Headers[TraceHeader] = traceId;
            if (requestId.Length is > 0 and <= 128)
                httpContext.Response.Headers[RequestIdHeader] = requestId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("TraceId", traceId))
        using (LogContext.PushProperty("RequestId", requestId))
        {
            await next(httpContext);
        }
    }
}
