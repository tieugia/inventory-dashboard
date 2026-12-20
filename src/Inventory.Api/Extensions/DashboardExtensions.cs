namespace Inventory.Api.Extensions;

internal static class DashboardExtensions
{
    private const string EntryFile = "index.html";
    private const string NonApiPaths = "{*path:nonfile:regex(^(?!api/|swagger|openapi|health|metrics).*$)}";

    /// <summary>
    /// Serves the built dashboard when it is bundled next to the API (single-container deploys).
    /// Does nothing when the dashboard runs in its own container.
    /// </summary>
    public static WebApplication UseBundledDashboard(this WebApplication app)
    {
        var webRoot = app.Environment.WebRootPath;
        if (webRoot is null || !File.Exists(Path.Combine(webRoot, EntryFile))) return app;

        app.UseDefaultFiles();
        app.UseStaticFiles();
        app.MapFallbackToFile(NonApiPaths, EntryFile);
        return app;
    }
}
