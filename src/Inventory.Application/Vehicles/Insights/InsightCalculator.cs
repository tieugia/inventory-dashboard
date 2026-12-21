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

        var dailyHoldingCost = Aging.DailyHoldingCost(vehicle.CostPrice.Amount, dealership.FloorplanRate);

        var facts = new VehicleFacts(
            ageDays,
            dealership.AgingThresholdDays,
            vehicle.CostPrice.Amount,
            vehicle.ListPrice.Amount,
            holdingCost,
            dailyHoldingCost,
            daysSupply,
            record.OpenAction?.Status);

        var isInStock = vehicle.Status == VehicleStatus.InStock;
        var netMargin = Aging.NetMargin(facts.GrossMargin, holdingCost);
        var priority = isInStock ? PriorityScorer.Score(facts) : new PriorityResult(0, []);
        TransferOption? transferOption = null;
        Recommendation? recommendation = null;
        if (isInStock)
        {
            transferOption = modelStatsIndex.BestElsewhere(dealership.Id, vehicle.Make, vehicle.Model);
            var candidate = transferOption is { } option
                ? new TransferCandidate(option.DealershipId, option.DaysSupplyAfterTransfer)
                : null;
            recommendation = ActionRecommender.Recommend(facts, candidate);
        }

        return new VehicleInsight(
            ageDays,
            Aging.BucketOf(ageDays),
            isInStock && facts.IsAging,
            // A new model year is on sale, so this unit loses value faster than its age alone suggests.
            isInStock && vehicle.Year < today.Year,
            holdingCost,
            dailyHoldingCost,
            netMargin,
            isInStock ? Aging.DaysUntilMarginGone(netMargin, dailyHoldingCost) : null,
            daysSupply,
            modelSoldLast90Days,
            priority,
            recommendation,
            transferOption);
    }
}
