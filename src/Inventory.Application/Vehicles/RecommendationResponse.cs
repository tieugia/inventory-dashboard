namespace Inventory.Application.Vehicles;

public sealed record RecommendationResponse(
    ActionType Type,
    string Instruction,
    string Rationale,
    string ExpectedImpact,
    decimal? TargetPrice,
    int? TargetDealershipId,
    string? TargetDealershipName,
    string PolicyVersion);
