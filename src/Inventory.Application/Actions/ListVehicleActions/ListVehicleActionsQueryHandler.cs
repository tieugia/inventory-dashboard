using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Abstractions.Persistence;

namespace Inventory.Application.Actions.ListVehicleActions;

public sealed class ListVehicleActionsQueryHandler(
    IVehicleRepository vehicles,
    IActionReadRepository actions) : IQueryHandler<ListVehicleActionsQuery, IReadOnlyList<ActionResponse>>
{
    public async Task<Result<IReadOnlyList<ActionResponse>>> HandleAsync(
        ListVehicleActionsQuery query, CancellationToken cancellationToken)
    {
        var vehicleId = new VehicleId(query.VehicleId);
        if (!await vehicles.ExistsAsync(vehicleId, cancellationToken))
            return VehicleErrors.NotFound(vehicleId);

        var vehicleActions = await actions.ListByVehicleAsync(vehicleId, cancellationToken);
        return Result.Success<IReadOnlyList<ActionResponse>>(vehicleActions.Select(ActionMapper.ToResponse).ToList());
    }
}
