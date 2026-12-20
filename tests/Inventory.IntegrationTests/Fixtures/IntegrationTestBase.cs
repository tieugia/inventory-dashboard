namespace Inventory.IntegrationTests.Fixtures;

public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected TestApp App { get; private set; } = null!;
    protected TestData Data => App.Data;

    public async Task InitializeAsync() => App = await TestApp.StartAsync();

    public async Task DisposeAsync() => await App.DisposeAsync();
}
