using Inventory.Application.Abstractions.Persistence;
using Inventory.Infrastructure.Database;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.IntegrationTests.Database;

/// <summary>
/// The behaviour every implementation of the persistence ports must have, written against the interfaces only.
/// Each test creates its own dealership, so tests do not see each other's data.
/// </summary>
public abstract class RepositoryContract<TFixture>(TFixture store) : IClassFixture<TFixture> where TFixture : StoreFixture
{
    private static readonly DateOnly Today = new(2026, 6, 30);
    private static readonly DateTimeOffset Now = new(2026, 6, 30, 3, 0, 0, 123, TimeSpan.Zero);

    private IInventoryReadRepository InventoryReads => store.Get<IInventoryReadRepository>();
    private IActionReadRepository ActionReads => store.Get<IActionReadRepository>();

    private Task<(Dealership Dealer, IReadOnlyList<Vehicle> Cars)> SeedAsync(
        params (string Make, string Model, int Age, decimal List, DateOnly? SoldOn)[] cars) =>
        store.InScopeAsync(async sp =>
        {
            var db = sp.GetRequiredService<InventoryDbContext>();
            var dealer = Dealership.Create($"Contract {Guid.NewGuid():N}", "Asia/Ho_Chi_Minh", 90, 0.095m);
            db.Dealerships.Add(dealer);
            await db.SaveChangesAsync(default);

            var vehicles = cars.Select(c => Vehicle.Create(
                vin: Vin.From(Guid.NewGuid().ToString("N")[..17].ToUpperInvariant()),
                dealershipId: dealer.Id,
                make: c.Make,
                model: c.Model,
                year: 2025,
                stockedOn: Today.AddDays(-c.Age),
                costPrice: Money.From(c.List - 2_000.55m),
                listPrice: Money.From(c.List),
                trim: "Base",
                status: c.SoldOn is null ? VehicleStatus.InStock : VehicleStatus.Sold,
                soldOn: c.SoldOn)).ToList();

            db.Vehicles.AddRange(vehicles);
            await db.SaveChangesAsync(default);
            return (dealer, (IReadOnlyList<Vehicle>)vehicles);
        });

    private Task<(SaveChangesResult Result, ActionId ActionId)> CreateActionAsync(
        VehicleId vehicleId, ActionType type = ActionType.Promotion, Money? target = null, DateTimeOffset? at = null) =>
        store.InScopeAsync(async sp =>
        {
            var actions = sp.GetRequiredService<IActionRepository>();
            var uow = sp.GetRequiredService<IUnitOfWork>();
            var action = VehicleAction.Create(vehicleId, type, "note", target, null, "lan", at ?? Now);
            actions.Add(action);
            var saveResult = await uow.SaveChangesAsync(default);
            return (saveResult, action.Id);
        });

    [Fact]
    public async Task Imported_rows_round_trip_with_exact_money_rates_and_dates()
    {
        var (dealer, cars) = await SeedAsync(("Ford", "Ranger", 10, 33_123.45m, null));

        var loadedDealership = await InventoryReads.GetDealershipAsync(dealer.Id, default);
        Assert.Equal(0.095m, loadedDealership!.FloorplanRate);
        Assert.Equal("Asia/Ho_Chi_Minh", loadedDealership.TimeZone);

        var loadedVehicle = (await InventoryReads.GetVehicleAsync(cars[0].Id, default))!.Vehicle;
        Assert.Equal(Money.From(33_123.45m), loadedVehicle.ListPrice);
        Assert.Equal(Money.From(31_122.90m), loadedVehicle.CostPrice);
        Assert.Equal(Today.AddDays(-10), loadedVehicle.StockedOn);
        Assert.Equal(VehicleStatus.InStock, loadedVehicle.Status);
    }

    [Fact]
    public async Task Search_filters_make_case_insensitively_counts_and_pages_stably()
    {
        var (dealer, _) = await SeedAsync(
            ("Ford", "Ranger", 10, 30_000m, null), ("Ford", "Everest", 50, 40_000m, null),
            ("FORD", "Ranger", 100, 31_000m, null), ("Toyota", "Corolla", 20, 25_000m, null),
            ("Ford", "Ranger", 5, 29_000m, Today.AddDays(-1)));

        var filter = new VehicleFilter(dealer.Id, Make: "ford");
        var (page1, total) = await InventoryReads.SearchVehiclesAsync(filter, new StoredSort(StoredSortField.StockedOn, false), 0, 2, default);
        var (page2, _) = await InventoryReads.SearchVehiclesAsync(filter, new StoredSort(StoredSortField.StockedOn, false), 2, 2, default);

        Assert.Equal(3, total); // sold car excluded by the default in-stock filter
        Assert.Equal([100, 50], page1.Select(r => Today.DayNumber - r.Vehicle.StockedOn.DayNumber));
        Assert.Equal([10], page2.Select(r => Today.DayNumber - r.Vehicle.StockedOn.DayNumber));
    }

    [Fact]
    public async Task Stocking_date_bounds_are_inclusive_and_price_sort_works()
    {
        var (dealer, _) = await SeedAsync(
            ("Kia", "Seltos", 30, 20_000m, null), ("Kia", "Seltos", 60, 22_000m, null), ("Kia", "Seltos", 61, 21_000m, null));

        var filter = new VehicleFilter(dealer.Id, StockedOnOrAfter: Today.AddDays(-60), StockedOnOrBefore: Today.AddDays(-30));
        var (items, total) = await InventoryReads.SearchVehiclesAsync(filter, new StoredSort(StoredSortField.ListPrice, true), 0, 10, default);

        Assert.Equal(2, total);
        Assert.Equal([Money.From(22_000m), Money.From(20_000m)], items.Select(r => r.Vehicle.ListPrice));
    }

    [Fact]
    public async Task Status_filter_null_means_all()
    {
        var (dealer, _) = await SeedAsync(("Mazda", "CX-5", 10, 30_000m, null), ("Mazda", "CX-5", 40, 30_000m, Today.AddDays(-3)));

        Assert.Equal(2, (await InventoryReads.ListVehiclesAsync(new VehicleFilter(dealer.Id, Status: null), default)).Count);
        Assert.Single(await InventoryReads.ListVehiclesAsync(new VehicleFilter(dealer.Id, Status: VehicleStatus.Sold), default));
    }

    [Fact]
    public async Task Only_one_open_action_per_vehicle_and_it_shows_on_the_vehicle()
    {
        var (_, cars) = await SeedAsync(("BMW", "X3", 120, 55_000m, null));
        var car = cars[0].Id;

        var (firstResult, id) = await CreateActionAsync(car);
        var (secondResult, _) = await CreateActionAsync(car, ActionType.Wholesale);

        Assert.Equal(SaveChangesResult.Saved, firstResult);
        Assert.Equal(SaveChangesResult.OpenActionConflict, secondResult);
        var open = (await InventoryReads.GetVehicleAsync(car, default))!.OpenAction;
        Assert.Equal(id, open!.Id);
        Assert.Equal(ActionStatus.Proposed, open.Status);
    }

    [Fact]
    public async Task Closing_an_action_frees_the_vehicle_for_a_new_one()
    {
        var (_, cars) = await SeedAsync(("BMW", "X3", 120, 55_000m, null));
        var (_, actionId) = await CreateActionAsync(cars[0].Id);

        var saveResult = await store.InScopeAsync(async sp =>
        {
            var actions = sp.GetRequiredService<IActionRepository>();
            var uow = sp.GetRequiredService<IUnitOfWork>();
            var stored = (await actions.GetByIdAsync(actionId, default))!;
            Assert.True(stored.Transition(ActionStatus.Cancelled, "minh", "no budget", Now).IsSuccess);
            return await uow.SaveChangesAsync(default);
        });

        Assert.Equal(SaveChangesResult.Saved, saveResult);
        Assert.Null((await InventoryReads.GetVehicleAsync(cars[0].Id, default))!.OpenAction);

        var (againResult, _) = await CreateActionAsync(cars[0].Id);
        Assert.Equal(SaveChangesResult.Saved, againResult);
    }

    [Fact]
    public async Task Stale_version_writes_nothing()
    {
        var (_, cars) = await SeedAsync(("Honda", "Civic", 100, 28_000m, null));
        var (_, actionId) = await CreateActionAsync(cars[0].Id);

        await using var scope1 = store.Get<IServiceScopeFactory>().CreateAsyncScope();
        await using var scope2 = store.Get<IServiceScopeFactory>().CreateAsyncScope();

        var winner = (await scope1.ServiceProvider.GetRequiredService<IActionRepository>().GetByIdAsync(actionId, default))!;
        var loser = (await scope2.ServiceProvider.GetRequiredService<IActionRepository>().GetByIdAsync(actionId, default))!;

        Assert.True(winner.Transition(ActionStatus.Approved, "minh", null, Now).IsSuccess);
        Assert.True(loser.Transition(ActionStatus.Cancelled, "an", null, Now).IsSuccess);

        Assert.Equal(SaveChangesResult.Saved, await scope1.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(default));
        Assert.Equal(SaveChangesResult.ConcurrencyConflict, await scope2.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(default));

        var stored = (await ActionReads.GetByIdAsync(actionId, default))!;
        Assert.Equal(ActionStatus.Approved, stored.Status);
        Assert.Equal(2, stored.Version);
        Assert.Equal(2, (await ActionReads.ListEventsAsync(actionId, default)).Count);
    }

    [Fact]
    public async Task Completing_with_a_new_price_updates_the_vehicle_and_keeps_an_ordered_audit_trail()
    {
        var (_, cars) = await SeedAsync(("Ford", "Ranger", 100, 33_000m, null));
        var (_, actionId) = await CreateActionAsync(cars[0].Id, ActionType.PriceReduction, Money.From(31_500.50m));

        await store.InScopeAsync(async sp =>
        {
            var action = (await sp.GetRequiredService<IActionRepository>().GetByIdAsync(actionId, default))!;
            Assert.True(action.Transition(ActionStatus.Approved, "minh", "ok", Now.AddMinutes(1)).IsSuccess);
            Assert.Equal(SaveChangesResult.Saved, await sp.GetRequiredService<IUnitOfWork>().SaveChangesAsync(default));
        });

        await store.InScopeAsync(async sp =>
        {
            var action = (await sp.GetRequiredService<IActionRepository>().GetByIdAsync(actionId, default))!;
            var vehicle = (await sp.GetRequiredService<IVehicleRepository>().GetByIdAsync(cars[0].Id, default))!;
            Assert.True(action.Transition(ActionStatus.Done, "an", null, Now.AddMinutes(2)).IsSuccess);
            Assert.True(vehicle.ReduceListPrice(Money.From(31_500.50m)).IsSuccess);
            Assert.Equal(SaveChangesResult.Saved, await sp.GetRequiredService<IUnitOfWork>().SaveChangesAsync(default));
        });

        Assert.Equal(Money.From(31_500.50m), (await InventoryReads.GetVehicleAsync(cars[0].Id, default))!.Vehicle.ListPrice);
        var events = await ActionReads.ListEventsAsync(actionId, default);
        Assert.Equal(
            [(null, ActionStatus.Proposed, "lan"), (ActionStatus.Proposed, ActionStatus.Approved, "minh"), (ActionStatus.Approved, ActionStatus.Done, "an")],
            events.Select(e => (e.FromStatus, e.ToStatus, e.Actor)));
        Assert.Equal(Now, events[0].At); // millisecond precision survives the round trip
        Assert.Equal(Money.From(31_500.50m), (await ActionReads.GetByIdAsync(actionId, default))!.TargetPrice);
    }

    [Fact]
    public async Task Actions_list_newest_first()
    {
        var (_, cars) = await SeedAsync(("Ford", "Ranger", 100, 33_000m, null));
        var (_, olderId) = await CreateActionAsync(cars[0].Id);

        await store.InScopeAsync(async sp =>
        {
            var olderAction = (await sp.GetRequiredService<IActionRepository>().GetByIdAsync(olderId, default))!;
            Assert.True(olderAction.Transition(ActionStatus.Cancelled, "x", null, Now).IsSuccess);
            await sp.GetRequiredService<IUnitOfWork>().SaveChangesAsync(default);
        });

        var (_, newerId) = await CreateActionAsync(cars[0].Id, ActionType.Other, at: Now.AddHours(1));

        Assert.Equal([newerId, olderId], (await ActionReads.ListByVehicleAsync(cars[0].Id, default)).Select(x => x.Id));
    }

    [Fact]
    public async Task Model_stats_count_stock_and_sales_in_the_window_per_dealership_ignoring_case()
    {
        var (dealer, _) = await SeedAsync(
            ("Ford", "Ranger", 10, 30_000m, null),
            ("FORD", "RANGER", 20, 30_000m, null),
            ("Ford", "Ranger", 40, 30_000m, Today.AddDays(-5)),
            ("Ford", "Ranger", 200, 30_000m, Today.AddDays(-120)), // sold before the window
            ("Kia", "Seltos", 10, 20_000m, null));

        var stats = (await InventoryReads.GetModelStatsAsync(Today.AddDays(-90), default)).Where(s => s.DealershipId == dealer.Id).ToList();

        var ranger = Assert.Single(stats, s => s.Model.Equals("Ranger", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(2, ranger.InStock);
        Assert.Equal(1, ranger.SoldInWindow);
        var seltos = Assert.Single(stats, s => s.Model == "Seltos");
        Assert.Equal((1, 0), (seltos.InStock, seltos.SoldInWindow));
    }
}
