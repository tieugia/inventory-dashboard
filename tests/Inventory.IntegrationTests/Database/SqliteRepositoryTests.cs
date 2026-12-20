namespace Inventory.IntegrationTests.Database;

public sealed class SqliteRepositoryTests(SqliteFixture store) : RepositoryContract<SqliteFixture>(store);
