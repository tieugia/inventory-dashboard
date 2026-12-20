namespace Inventory.Application.Vehicles;

public sealed record RecommendationResponse(
    ActionType Type,
    string Rationale,
    decimal? TargetPrice,
    int? TargetDealershipId,
    string? TargetDealershipName);
