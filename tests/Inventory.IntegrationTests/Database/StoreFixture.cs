using Inventory.Infrastructure;
using Inventory.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.IntegrationTests.Database;

/// <summary>
/// Wires the Infrastructure persistence module directly so repository contracts can be verified
/// independently of the HTTP layer.
/// </summary>
public abstract class StoreFixture : IAsyncLifetime
{
    private ServiceProvider? _services;

    protected abstract Task<string> StartAsync();
    protected virtual Task StopAsync() => Task.CompletedTask;

    public async Task InitializeAsync()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Inventory"] = await StartAsync(),
        }).Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(config);
        _services = services.BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<InventoryDbContext>().Database.MigrateAsync(default);
    }

    public async Task DisposeAsync()
    {
        if (_services is not null) await _services.DisposeAsync();
        await StopAsync();
    }

    /// <summary>A fresh scope per call, like one HTTP request.</summary>
    public T Get<T>() where T : notnull =>
        _services!.CreateScope().ServiceProvider.GetRequiredService<T>();

    /// <summary>Runs a unit of work within a single DI scope, like one HTTP request.</summary>
    public async Task<TResult> InScopeAsync<TResult>(Func<IServiceProvider, Task<TResult>> work)
    {
        await using var scope = _services!.CreateAsyncScope();
        return await work(scope.ServiceProvider);
    }

    public async Task InScopeAsync(Func<IServiceProvider, Task> work)
    {
        await using var scope = _services!.CreateAsyncScope();
        await work(scope.ServiceProvider);
    }
}
