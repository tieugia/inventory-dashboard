namespace Inventory.Application.Vehicles;

public sealed record VehicleDetailResponse(
    VehicleSummaryResponse Vehicle,
    decimal DailyHoldingCost,
    decimal GrossMargin,
    decimal? ModelDaysSupply,
    int AgingThresholdDays,
    IReadOnlyList<PriorityReasonResponse> PriorityReasons,
    RecommendationResponse? Recommendation);
