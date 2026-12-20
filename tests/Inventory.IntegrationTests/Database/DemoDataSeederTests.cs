using Inventory.Infrastructure.Database;
using Inventory.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.IntegrationTests.Database;

public sealed class DemoDataSeederTests(SqliteFixture store) : IClassFixture<SqliteFixture>
{
    [Fact]
    public Task Every_demo_dealership_marks_stock_as_aging_from_day_91() =>
        store.InScopeAsync(async services =>
        {
            await services.GetRequiredService<DemoDataSeeder>().SeedAsync(default);
            var db = services.GetRequiredService<InventoryDbContext>();
            var dealerships = await db.Dealerships.AsNoTracking().ToListAsync();

            Assert.NotEmpty(dealerships);
            Assert.All(dealerships, dealer =>
            {
                Assert.False(dealer.IsVehicleAging(90));
                Assert.True(dealer.IsVehicleAging(91));
            });
        });
}
