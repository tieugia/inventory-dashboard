using Inventory.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Seeding;

public sealed class DemoDataSeeder(InventoryDbContext dbContext, TimeProvider clock)
{
    private const int DeterministicSeed = 20261218;
    private const int SalesHistoryDays = 180;

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.Dealerships.AnyAsync(cancellationToken)) return;

        var random = new Random(DeterministicSeed);
        var usedVins = new HashSet<string>();
        Dealership? primaryDealership = null;

        foreach (var dealerSpec in DemoCatalog.Dealers)
        {
            var dealership = Dealership.Create(dealerSpec.Name, dealerSpec.TimeZone, Aging.DefaultThresholdDays, dealerSpec.Rate);
            dbContext.Dealerships.Add(dealership);
            await dbContext.SaveChangesAsync(cancellationToken);
            primaryDealership ??= dealership;

            var today = dealership.LocalToday(clock);
            var vehicleBatch = BuildDealerStock(dealership.Id, dealerSpec, today, random, usedVins);
            dbContext.Vehicles.AddRange(vehicleBatch);
            await dbContext.SaveChangesAsync(cancellationToken);
            dbContext.ChangeTracker.Clear();
        }

        await SeedSampleActionsAsync(primaryDealership!, cancellationToken);
    }

    private static List<Vehicle> BuildDealerStock(
        DealershipId dealershipId, DealerSpec dealerSpec, DateOnly today, Random random, HashSet<string> usedVins)
    {
        var vehicleBatch = new List<Vehicle>();
        var carriedModels = DemoCatalog.Models.OrderBy(_ => random.Next()).Take(dealerSpec.Lines).ToList();

        foreach (var modelSpec in carriedModels)
        {
            var healthSpec = DemoRandom.PickHealth(random);
            var dailySalesRate = modelSpec.Demand * dealerSpec.Volume * healthSpec.DemandFactor / 90.0;

            for (var daysAgo = 0; daysAgo < SalesHistoryDays; daysAgo++)
            {
                var salesCount = DemoRandom.SamplePoisson(random, dailySalesRate);
                for (var saleIndex = 0; saleIndex < salesCount; saleIndex++)
                {
                    var ageAtSale = DemoRandom.SampleAgeDays(random, healthSpec.Class == StockHealth.BelowTarget ? 15 : 30);
                    vehicleBatch.Add(CreateVehicle(
                        dealershipId,
                        modelSpec,
                        today.AddDays(-(daysAgo + ageAtSale)),
                        random,
                        usedVins,
                        soldOn: today.AddDays(-daysAgo)));
                }
            }

            var unitsOnHand = healthSpec.Class == StockHealth.SlowObsolete
                ? random.Next(2, 5)
                : Math.Max(
                    healthSpec.Class == StockHealth.BelowTarget ? 0 : 1,
                    (int)Math.Round(dailySalesRate * random.Next(healthSpec.MinSupplyDays, healthSpec.MaxSupplyDays + 1)));

            for (var unitIndex = 0; unitIndex < unitsOnHand; unitIndex++)
            {
                var ageDays = DemoRandom.SampleAgeDays(random, healthSpec.MedianAge);
                vehicleBatch.Add(CreateVehicle(dealershipId, modelSpec, today.AddDays(-ageDays), random, usedVins, soldOn: null));
            }
        }

        return vehicleBatch;
    }

    private static Vehicle CreateVehicle(
        DealershipId dealershipId, ModelSpec modelSpec, DateOnly stockedOn, Random random, HashSet<string> usedVins, DateOnly? soldOn)
    {
        var costPrice = Math.Round(modelSpec.BaseCost * (decimal)(0.94 + random.NextDouble() * 0.14) / 10m) * 10m;
        var markupRate = (decimal)(0.07 + random.NextDouble() * 0.07);
        var listPrice = Math.Round(costPrice * (1 + markupRate) / 100m) * 100m - 10m;

        return Vehicle.Create(
            vin: Vin.From(DemoRandom.GenerateUniqueVin(random, usedVins)),
            dealershipId: dealershipId,
            make: modelSpec.Make,
            model: modelSpec.Model,
            year: stockedOn.Year - random.Next(0, 2),
            stockedOn: stockedOn,
            costPrice: Money.From(costPrice),
            listPrice: Money.From(listPrice),
            trim: modelSpec.Trims[random.Next(modelSpec.Trims.Length)],
            status: soldOn is null ? VehicleStatus.InStock : VehicleStatus.Sold,
            soldOn: soldOn);
    }

    private async Task SeedSampleActionsAsync(Dealership dealership, CancellationToken cancellationToken)
    {
        var today = dealership.LocalToday(clock);
        var agingCutoff = today.AddDays(-dealership.AgingThresholdDays - 1);
        var oldestAgingVehicles = await dbContext.Vehicles
            .AsNoTracking()
            .Where(vehicle => vehicle.DealershipId == dealership.Id
                              && vehicle.Status == VehicleStatus.InStock
                              && vehicle.StockedOn <= agingCutoff)
            .OrderBy(vehicle => vehicle.StockedOn)
            .Take(3)
            .ToListAsync(cancellationToken);

        if (oldestAgingVehicles.Count < 3) return;

        var now = clock.GetUtcNowMilliseconds();

        var wholesaleAction = VehicleAction.Create(
            oldestAgingVehicles[0].Id, ActionType.Wholesale, "Book into Thursday auction.", null, null, "lan.nguyen", now.AddDays(-3));
        wholesaleAction.Transition(ActionStatus.Approved, "minh.tran", "Approved, floor price at cost.", now.AddDays(-2));
        dbContext.VehicleActions.Add(wholesaleAction);

        var reducedTargetPrice = Money.From(Math.Round(oldestAgingVehicles[1].ListPrice.Amount * 0.95m / 50m) * 50m);
        var priceReductionAction = VehicleAction.Create(
            oldestAgingVehicles[1].Id, ActionType.PriceReduction, "Drop 5% before month end.", reducedTargetPrice, null, "lan.nguyen", now.AddDays(-1));
        dbContext.VehicleActions.Add(priceReductionAction);

        var promotionAction = VehicleAction.Create(
            oldestAgingVehicles[2].Id, ActionType.Promotion, "Free service pack, weekend ad.", null, null, "lan.nguyen", now.AddDays(-10));
        promotionAction.Transition(ActionStatus.Cancelled, "minh.tran", "No budget for the ad this month.", now.AddDays(-9));
        dbContext.VehicleActions.Add(promotionAction);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
