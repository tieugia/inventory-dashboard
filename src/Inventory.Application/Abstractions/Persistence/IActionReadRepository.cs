namespace Inventory.Application.Abstractions.Persistence;

public interface IActionReadRepository
{
    Task<VehicleAction?> GetByIdAsync(ActionId actionId, CancellationToken cancellationToken);
    Task<IReadOnlyList<VehicleAction>> ListByVehicleAsync(VehicleId vehicleId, CancellationToken cancellationToken);
    /// <summary>Every action on the vehicles this dealership holds or held last, with what became of the vehicle.</summary>
    Task<IReadOnlyList<ActionOutcome>> ListOutcomesAsync(DealershipId dealershipId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ActionEvent>> ListEventsAsync(ActionId actionId, CancellationToken cancellationToken);
}
