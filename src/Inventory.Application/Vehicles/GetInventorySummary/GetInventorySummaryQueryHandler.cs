using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Abstractions.Persistence;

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

        var agingMetrics = vehicleMetrics.Where(metric => metric.IsAging).ToList();
        var agingDailyHoldingCost = agingMetrics.Sum(metric => metric.DailyHoldingCost);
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
            vehicleMetrics.Sum(metric => metric.DailyHoldingCost),
            agingDailyHoldingCost,
            agingMetrics.Count(metric => metric.OpenActionStatus is null),
            agingMetrics.Sum(metric => metric.HoldingCost),
            agingMetrics.Sum(metric => metric.GrossMargin),
            agingNetMargin,
            agingMetrics.Count == 0 ? null : Aging.DaysUntilMarginGone(agingNetMargin, agingDailyHoldingCost),
            BuildPlanCoverage(agingMetrics),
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
            return new AgingPlanStageResponse(stage.Stage, unitsAtStage.Count, unitsAtStage.Sum(metric => metric.DailyHoldingCost));
        }).ToList();
    }

    private static VehicleStockMetric BuildStockMetric(VehicleRecord record, Dealership dealership, DateOnly today)
    {
        var ageDays = record.Vehicle.AgeDays(today);
        var costAmount = record.Vehicle.CostPrice.Amount;
        return new VehicleStockMetric(
            costAmount,
            Aging.BucketOf(ageDays),
            dealership.IsVehicleAging(ageDays),
            Aging.HoldingCost(costAmount, dealership.FloorplanRate, ageDays),
            Aging.DailyHoldingCost(costAmount, dealership.FloorplanRate),
            record.Vehicle.ListPrice.Amount - costAmount,
            record.OpenAction?.Status);
    }

    private sealed record VehicleStockMetric(
        decimal CostPrice,
        AgeBucket Bucket,
        bool IsAging,
        decimal HoldingCost,
        decimal DailyHoldingCost,
        decimal GrossMargin,
        ActionStatus? OpenActionStatus);
}
