using Inventory.Application.Abstractions.Messaging;

namespace Inventory.Application.Actions.UpdateActionStatus;

public sealed record UpdateActionStatusCommand(
    long ActionId,
    ActionStatus? Status,
    string? Note,
    int? ExpectedVersion) : ICommand<ActionResponse>;
