using Inventory.Application.Abstractions.Messaging;

namespace Inventory.Application.Actions.ListVehicleActions;

public sealed record ListVehicleActionsQuery(int VehicleId) : IQuery<IReadOnlyList<ActionResponse>>;
