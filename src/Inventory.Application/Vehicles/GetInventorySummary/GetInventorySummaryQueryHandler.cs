using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Abstractions.Persistence;
using Inventory.Application.Vehicles.Insights;

namespace Inventory.Application.Vehicles.GetInventorySummary;

public sealed class GetInventorySummaryQueryHandler(
    IInventoryReadRepository inventoryReads,
    TimeProvider clock) : IQueryHandler<GetInventorySummaryQuery, InventorySummaryResponse>
{
    public async Task<Result<InventorySummaryResponse>> HandleAsync(
        GetInventorySummaryQuery query, CancellationToken cancellationToken)
    {
        var dealershipId = new DealershipId(query.DealershipId);
        var dealership = await inventoryReads.GetDealershipAsync(dealershipId, cancellationToken);
        if (dealership is null)
            return DealershipErrors.NotFound(dealershipId);

        var today = dealership.LocalToday(clock);
        var inStockRecords = await inventoryReads.ListVehiclesAsync(new VehicleFilter(dealershipId), cancellationToken);
        var vehicleMetrics = inStockRecords.Select(record => BuildStockMetric(record, dealership, today)).ToList();

        var bucketSummaries = Enum.GetValues<AgeBucket>().Select(bucket =>
        {
            var unitsInBucket = vehicleMetrics.Where(metric => metric.Bucket == bucket).ToList();
            return new AgeBucketSummaryResponse(
                Aging.BucketLabel(bucket),
                unitsInBucket.Count,
                unitsInBucket.Sum(metric => metric.CostPrice),
                unitsInBucket.Sum(metric => metric.HoldingCost));
        }).ToList();

        var salesStats = await inventoryReads.GetModelStatsAsync(today.AddDays(-ModelStatsIndex.WindowDays), cancellationToken);
        var modelStatsIndex = new ModelStatsIndex(salesStats, [dealership]);

        var agingMetrics = vehicleMetrics.Where(metric => metric.IsAging).ToList();
        var agingDailyCost = agingMetrics.Sum(metric => metric.DailyCost);
        var agingNetMargin = agingMetrics.Sum(metric => Aging.NetMargin(metric.GrossMargin, metric.HoldingCost));
        var agingShare = vehicleMetrics.Count == 0
            ? 0
            : Math.Round(agingMetrics.Count / (decimal)vehicleMetrics.Count, 3);

        return new InventorySummaryResponse(
            query.DealershipId,
            today,
            dealership.AgingThresholdDays,
            vehicleMetrics.Count,
            agingMetrics.Count,
            agingShare,
            vehicleMetrics.Sum(metric => metric.CostPrice),
            vehicleMetrics.Sum(metric => metric.HoldingCost),
            vehicleMetrics.Sum(metric => metric.DailyCost),
            agingDailyCost,
            vehicleMetrics.Sum(metric => metric.DailyInterest),
            agingMetrics.Sum(metric => metric.DailyInterest),
            agingMetrics.Count(metric => metric.OpenActionStatus is null),
            agingMetrics.Max(metric => Aging.DaysAgingWithoutAction(metric.AgeDays, dealership.AgingThresholdDays, metric.OpenActionStatus is not null)),
            agingMetrics.Sum(metric => metric.HoldingCost),
            agingMetrics.Sum(metric => metric.GrossMargin),
            agingNetMargin,
            agingMetrics.Count == 0 ? null : Aging.DaysUntilMarginGone(agingNetMargin, agingDailyCost),
            BuildPlanCoverage(agingMetrics),
            BuildApproachingAging(vehicleMetrics, dealership),
            BuildStockByModel(vehicleMetrics, dealership, modelStatsIndex),
            bucketSummaries);
    }

    private static List<AgingPlanStageResponse> BuildPlanCoverage(IReadOnlyList<VehicleStockMetric> agingMetrics)
    {
        (string Stage, ActionStatus? Status)[] stages =
        [
            (AgingPlanStageResponse.NoPlan, null),
            (AgingPlanStageResponse.Proposed, ActionStatus.Proposed),
            (AgingPlanStageResponse.Approved, ActionStatus.Approved),
        ];

        return stages.Select(stage =>
        {
            var unitsAtStage = agingMetrics.Where(metric => metric.OpenActionStatus == stage.Status).ToList();
            return new AgingPlanStageResponse(stage.Stage, unitsAtStage.Count, unitsAtStage.Sum(metric => metric.DailyCost));
        }).ToList();
    }

    private static ApproachingAgingResponse BuildApproachingAging(
        IReadOnlyList<VehicleStockMetric> vehicleMetrics, Dealership dealership)
    {
        var range = Aging.ApproachingRange(dealership.AgingThresholdDays);
        var approaching = vehicleMetrics
            .Where(metric => Aging.IsApproachingAging(metric.AgeDays, dealership.AgingThresholdDays))
            .ToList();

        return new ApproachingAgingResponse(
            Aging.ApproachingWindowDays,
            approaching.Count,
            range.MinDays,
            range.MaxDays!.Value,
            approaching.Sum(metric => metric.DailyCost));
    }

    // Most aging units first, so the model where the problem sits is at the top.
    private static List<ModelStockResponse> BuildStockByModel(
        IReadOnlyList<VehicleStockMetric> vehicleMetrics, Dealership dealership, ModelStatsIndex modelStatsIndex) =>
        vehicleMetrics
            .GroupBy(metric => (Make: metric.Make.Trim().ToUpperInvariant(), Model: metric.Model.Trim().ToUpperInvariant()))
            .Select(group =>
            {
                var first = group.First();
                var agingUnits = group.Where(metric => metric.IsAging).ToList();
                var daysSupply = modelStatsIndex.DaysSupply(dealership.Id, first.Make, first.Model);
                return new ModelStockResponse(
                    first.Make,
                    first.Model,
                    group.Count(),
                    agingUnits.Count,
                    agingUnits.Sum(metric => metric.DailyCost),
                    daysSupply,
                    modelStatsIndex.Get(dealership.Id, first.Make, first.Model)?.SoldInWindow ?? 0,
                    Aging.IsOverstocked(group.Count(), daysSupply, dealership.Policy.SlowDaysSupply));
            })
            .OrderByDescending(model => model.AgingUnits)
            .ThenByDescending(model => model.AgingDailyCost)
            .ThenBy(model => model.Make, StringComparer.OrdinalIgnoreCase)
            .ThenBy(model => model.Model, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static VehicleStockMetric BuildStockMetric(VehicleRecord record, Dealership dealership, DateOnly today)
    {
        var ageDays = record.Vehicle.AgeDays(today);
        var costAmount = record.Vehicle.CostPrice.Amount;
        return new VehicleStockMetric(
            record.Vehicle.Make,
            record.Vehicle.Model,
            ageDays,
            costAmount,
            Aging.BucketOf(ageDays),
            dealership.IsVehicleAging(ageDays),
            Aging.HoldingCost(costAmount, dealership.FloorplanRate, ageDays),
            Aging.DailyCost(costAmount, record.Vehicle.ListPrice.Amount, dealership.FloorplanRate, dealership.Policy),
            Aging.DailyInterest(costAmount, dealership.FloorplanRate),
            record.Vehicle.ListPrice.Amount - costAmount,
            record.OpenAction?.Status);
    }

    private sealed record VehicleStockMetric(
        string Make,
        string Model,
        int AgeDays,
        decimal CostPrice,
        AgeBucket Bucket,
        bool IsAging,
        decimal HoldingCost,
        decimal DailyCost,
        decimal DailyInterest,
        decimal GrossMargin,
        ActionStatus? OpenActionStatus);
}
