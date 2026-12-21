using Inventory.Domain.Intake;

namespace Inventory.Application.Abstractions.Persistence;

/// <summary>What the event intake needs from storage: the idempotency ledger, vehicles by VIN and the open action to close.</summary>
public interface IEventIntakeStore
{
    Task<ProcessedEvent?> FindProcessedAsync(string idempotencyKey, CancellationToken cancellationToken);
    Task<Vehicle?> FindVehicleByVinAsync(Vin vin, CancellationToken cancellationToken);
    Task<VehicleAction?> FindOpenActionAsync(VehicleId vehicleId, CancellationToken cancellationToken);
    void Add(Vehicle vehicle);
    void Add(ProcessedEvent processedEvent);

    /// <summary>Saves the vehicle change and the ledger row in one transaction. False when another request won the race.</summary>
    Task<bool> TrySaveAsync(Func<VehicleId> vehicleId, ProcessedEvent processedEvent, ActionId? closedActionId, CancellationToken cancellationToken);
}
