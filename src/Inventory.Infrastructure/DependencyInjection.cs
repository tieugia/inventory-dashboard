using Inventory.Application.Abstractions.Authentication;
using Inventory.Application.Abstractions.Observability;
using Inventory.Application.Abstractions.Persistence;
using Inventory.Infrastructure.Authentication;
using Inventory.Infrastructure.Database;
using Inventory.Infrastructure.Observability;
using Inventory.Infrastructure.Repositories;
using Inventory.Infrastructure.Seeding;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IUserContext, HttpUserContext>();

        services.AddAuthentication(ActorAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, ActorAuthenticationHandler>(ActorAuthenticationHandler.SchemeName, null);
        services.AddAuthorization();

        services.TryAddSingleton(TimeProvider.System);

        var connectionString = configuration.GetConnectionString("Inventory") ?? "Data Source=inventory.db";
        if (IsInMemory(connectionString))
            services.AddSingleton(new InMemoryKeepAlive(connectionString));

        services.AddDbContext<InventoryDbContext>(options =>
            options.UseSqlite(connectionString)
                .ReplaceService<IRelationalAnnotationProvider, StronglyTypedIdSqliteAnnotationProvider>());

        services.AddScoped<IUnitOfWork, EfCoreUnitOfWork>();
        services.AddScoped<IDealershipRepository, DealershipRepository>();
        services.AddScoped<IVehicleRepository, VehicleRepository>();
        services.AddScoped<IActionRepository, ActionRepository>();
        services.AddScoped<IEventIntakeStore, EventIntakeStore>();
        services.AddScoped<IActionReadRepository, ActionReadRepository>();
        services.AddScoped<IInventoryReadRepository, InventoryReadRepository>();

        services.AddHealthChecks().AddDbContextCheck<InventoryDbContext>("database");

        services.AddMetrics();
        services.AddSingleton<IInventoryMetrics, OpenTelemetryInventoryMetrics>();
        services.AddScoped<DemoDataSeeder>();
        return services;
    }

    public static async Task InitializeDatabaseAsync(
        this IServiceProvider services, bool seed, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken);

        if (seed)
            await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync(cancellationToken);
    }

    private static bool IsInMemory(string connectionString)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString);
        return builder.Mode == SqliteOpenMode.Memory || builder.DataSource == ":memory:";
    }

    private sealed class InMemoryKeepAlive : IDisposable
    {
        private readonly SqliteConnection _connection;

        public InMemoryKeepAlive(string connectionString)
        {
            _connection = new SqliteConnection(connectionString);
            _connection.Open();
        }

        public void Dispose() => _connection.Dispose();
    }
}
