namespace Inventory.Application.Actions;

public sealed record ActionEventResponse(
    long Id,
    ActionStatus? FromStatus,
    ActionStatus ToStatus,
    string Actor,
    string? Note,
    DateTimeOffset At);
