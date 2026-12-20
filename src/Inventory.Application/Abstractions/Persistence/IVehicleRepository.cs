namespace Inventory.Application.Abstractions.Persistence;

public interface IVehicleRepository
{
    Task<Vehicle?> GetByIdAsync(VehicleId vehicleId, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(VehicleId vehicleId, CancellationToken cancellationToken);
    Task<ActionId?> GetOpenActionIdAsync(VehicleId vehicleId, CancellationToken cancellationToken);
}
