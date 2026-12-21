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
    decimal DailyCost,
    decimal AgingDailyCost,
    decimal DailyInterest,
    decimal AgingDailyInterest,
    int AgingUnitsWithoutAction,
    decimal AgingHoldingCostToDate,
    decimal AgingGrossMargin,
    decimal AgingNetMargin,
    int? AgingDaysUntilMarginGone,
    IReadOnlyList<AgingPlanStageResponse> AgingPlanCoverage,
    ApproachingAgingResponse ApproachingAging,
    IReadOnlyList<ModelStockResponse> StockByModel,
    IReadOnlyList<AgeBucketSummaryResponse> Buckets);
