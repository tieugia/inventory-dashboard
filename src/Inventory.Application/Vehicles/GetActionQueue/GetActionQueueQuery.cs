using Inventory.Application.Abstractions.Messaging;

namespace Inventory.Application.Vehicles.GetActionQueue;

/// <param name="Stage">all (default), needs_action, proposed or approved.</param>
public sealed record GetActionQueueQuery(
    int DealershipId,
    string? Stage = null,
    int? Page = null,
    int? PageSize = null) : IQuery<ActionQueueResponse>;
