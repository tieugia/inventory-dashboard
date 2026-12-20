namespace Inventory.IntegrationTests.Database;

public sealed class SqliteFixture : StoreFixture
{
    protected override Task<string> StartAsync() =>
        Task.FromResult($"Data Source=contract-{Guid.NewGuid():N};Mode=Memory;Cache=Shared");
}
