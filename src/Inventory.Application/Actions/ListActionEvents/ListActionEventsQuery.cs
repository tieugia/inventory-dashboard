using Inventory.Application.Abstractions.Messaging;

namespace Inventory.Application.Actions.ListActionEvents;

public sealed record ListActionEventsQuery(long ActionId) : IQuery<IReadOnlyList<ActionEventResponse>>;
