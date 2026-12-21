namespace Inventory.Application.Vehicles;

public sealed record OpenActionResponse(long Id, ActionType Type, ActionStatus Status, int Version, string CreatedBy);
