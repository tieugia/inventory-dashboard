using Inventory.Application.Abstractions.Messaging;

namespace Inventory.Application.Actions.GetAction;

public sealed record GetActionByIdQuery(long ActionId) : IQuery<ActionResponse>;
