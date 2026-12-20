namespace Inventory.Application.Vehicles.GetInventorySummary;

public sealed record InventorySummaryResponse(
    int DealershipId,
    DateOnly AsOf,
    int AgingThresholdDays,
    int UnitsInStock,
    int AgingUnits,
    decimal AgingShare,
    decimal StockValueAtCost,
    decimal HoldingCostToDate,
    decimal DailyHoldingCost,
    decimal AgingDailyHoldingCost,
    int AgingUnitsWithoutAction,
    decimal AgingHoldingCostToDate,
    decimal AgingGrossMargin,
    IReadOnlyList<AgingPlanStageResponse> AgingPlanCoverage,
    IReadOnlyList<AgeBucketSummaryResponse> Buckets);
