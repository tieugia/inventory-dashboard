using Inventory.Application.Abstractions.Messaging;

namespace Inventory.Application.Actions.CreateAction;

public sealed record CreateActionCommand(
    int VehicleId,
    ActionType? Type,
    string? Note,
    decimal? TargetPrice,
    int? TargetDealershipId) : ICommand<ActionResponse>;
