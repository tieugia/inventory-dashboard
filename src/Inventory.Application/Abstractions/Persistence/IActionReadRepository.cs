namespace Inventory.Application.Abstractions.Persistence;

public interface IActionReadRepository
{
    Task<VehicleAction?> GetByIdAsync(ActionId actionId, CancellationToken cancellationToken);
    Task<IReadOnlyList<VehicleAction>> ListByVehicleAsync(VehicleId vehicleId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ActionEvent>> ListEventsAsync(ActionId actionId, CancellationToken cancellationToken);
}
