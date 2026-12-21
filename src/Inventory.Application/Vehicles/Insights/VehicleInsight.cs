namespace Inventory.Application.Vehicles.Insights;

public sealed record VehicleInsight(
    int AgeDays,
    AgeBucket Bucket,
    bool IsAging,
    bool IsPriorModelYear,
    decimal HoldingCost,
    decimal DailyCost,
    decimal DailyInterest,
    decimal NetMargin,
    int? DaysUntilMarginGone,
    int? DaysAgingWithoutAction,
    decimal? ModelDaysSupply,
    int ModelSoldLast90Days,
    PriorityResult Priority,
    Recommendation? Recommendation,
    TransferOption? TransferOption);
