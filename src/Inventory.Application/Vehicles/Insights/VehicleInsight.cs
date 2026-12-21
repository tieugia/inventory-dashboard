namespace Inventory.Application.Vehicles.Insights;

public sealed record VehicleInsight(
    int AgeDays,
    AgeBucket Bucket,
    bool IsAging,
    decimal HoldingCost,
    decimal DailyHoldingCost,
    decimal NetMargin,
    int? DaysUntilMarginGone,
    decimal? ModelDaysSupply,
    int ModelSoldLast90Days,
    PriorityResult Priority,
    Recommendation? Recommendation,
    TransferOption? TransferOption);
