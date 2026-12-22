using Inventory.Application.Abstractions.Persistence;

namespace Inventory.Application.Vehicles.Insights;

public static class InsightCalculator
{
    public static VehicleInsight For(VehicleRecord record, Dealership dealership, DateOnly today, ModelStatsIndex modelStatsIndex)
    {
        var vehicle = record.Vehicle;
        var ageDays = vehicle.AgeDays(today);
        var holdingCost = Aging.HoldingCost(vehicle.CostPrice.Amount, dealership.FloorplanRate, ageDays);
        var modelStats = modelStatsIndex.Get(dealership.Id, vehicle.Make, vehicle.Model);
        var daysSupply = modelStatsIndex.DaysSupply(dealership.Id, vehicle.Make, vehicle.Model);
        var modelSoldLast90Days = modelStats?.SoldInWindow ?? 0;

        // A vehicle that has left the lot costs nothing more to hold.
        var isInStock = vehicle.Status == VehicleStatus.InStock;
        var dailyInterest = isInStock ? Aging.DailyInterest(vehicle.CostPrice.Amount, dealership.FloorplanRate) : 0m;
        var dailyCost = isInStock ? dailyInterest + Aging.DailyPriceErosion(vehicle.ListPrice.Amount, dealership.Policy) : 0m;

        var facts = new VehicleFacts(
            ageDays,
            dealership.AgingThresholdDays,
            vehicle.CostPrice.Amount,
            vehicle.ListPrice.Amount,
            holdingCost,
            dailyCost,
            daysSupply,
            record.OpenAction?.Status);

        var netMargin = Aging.NetMargin(facts.GrossMargin, holdingCost);
        var priority = isInStock ? PriorityScorer.Score(facts, dealership.Policy) : new PriorityResult(0, []);
        TransferOption? transferOption = null;
        Recommendation? recommendation = null;
        if (isInStock)
        {
            transferOption = modelStatsIndex.BestElsewhere(dealership.Id, vehicle.Make, vehicle.Model);
            var candidate = transferOption is { } option
                ? new TransferCandidate(option.DealershipId, option.DaysSupplyAfterTransfer)
                : null;
            recommendation = ActionRecommender.Recommend(facts, candidate, dealership.Policy);
        }

        return new VehicleInsight(
            ageDays,
            Aging.BucketOf(ageDays),
            isInStock && facts.IsAging,
            // A new model year is on sale, so this unit loses value faster than its age alone suggests.
            isInStock && vehicle.Year < today.Year,
            holdingCost,
            dailyCost,
            dailyInterest,
            netMargin,
            isInStock ? Aging.DaysUntilMarginGone(netMargin, dailyCost) : null,
            isInStock ? Aging.DaysAgingWithoutAction(ageDays, dealership.AgingThresholdDays, record.OpenAction is not null) : null,
            daysSupply,
            modelSoldLast90Days,
            priority,
            recommendation,
            transferOption);
    }
}
