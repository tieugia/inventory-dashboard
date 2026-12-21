namespace Inventory.Application.Actions;

public sealed record ActionResponse(
    long Id,
    int VehicleId,
    ActionType Type,
    ActionStatus Status,
    string? Note,
    decimal? TargetPrice,
    int? TargetDealershipId,
    string CreatedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int Version,
    IReadOnlyList<ActionStatus> AllowedNextStatuses,
    ActionType? SuggestedType = null,
    string? PolicyVersion = null,
    bool? FollowedSuggestion = null);
