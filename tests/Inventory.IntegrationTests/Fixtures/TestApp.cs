using System.Text.Json;
using System.Text.Json.Serialization;
using Inventory.Infrastructure.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.IntegrationTests.Fixtures;

/// <summary>
/// The real API over HTTP, on a private in-memory SQLite database (migrated like production),
/// with a fixed clock and a small hand-made data set whose ages are known exactly.
/// </summary>
public sealed class TestApp : WebApplicationFactory<Program>
{
    /// <summary>03:00 UTC = 10:00 in Ho Chi Minh City, 04:00 in London: 30 June 2026 everywhere.</summary>
    public static readonly DateTimeOffset Now = new(2026, 6, 30, 3, 0, 0, TimeSpan.Zero);
    public static readonly DateOnly Today = new(2026, 6, 30);

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };

    private readonly string _dbName = $"inventory-test-{Guid.NewGuid():N}";

    public TestData Data { get; private set; } = null!;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Inventory", $"Data Source={_dbName};Mode=Memory;Cache=Shared");
        builder.UseSetting("Seed:Enabled", "false");
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(new FixedClock(Now)));
    }

    public static async Task<TestApp> StartAsync()
    {
        var app = new TestApp();
        _ = app.Server; // boots the host: migrations run here
        app.Data = await TestData.SeedAsync(app);
        return app;
    }

    public HttpClient Client(string? user = "lan")
    {
        var client = CreateClient();
        if (user is not null) client.DefaultRequestHeaders.Add("X-User", user);
        return client;
    }

    public async Task<T> InDbAsync<T>(Func<InventoryDbContext, Task<T>> work)
    {
        await using var scope = Services.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<InventoryDbContext>());
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
