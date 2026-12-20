namespace Inventory.Application.Vehicles;

public sealed record RecommendationResponse(
    ActionType Type,
    string Instruction,
    string Rationale,
    decimal? TargetPrice,
    int? TargetDealershipId,
    string? TargetDealershipName);
