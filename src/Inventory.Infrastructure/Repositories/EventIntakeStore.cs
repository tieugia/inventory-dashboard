using Inventory.Application.Abstractions.Persistence;
using Inventory.Domain.Intake;
using Inventory.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

internal sealed class EventIntakeStore(InventoryDbContext dbContext) : IEventIntakeStore
{
    public Task<ProcessedEvent?> FindProcessedAsync(string idempotencyKey, CancellationToken cancellationToken) =>
        dbContext.ProcessedEvents.AsNoTracking()
            .SingleOrDefaultAsync(processed => processed.IdempotencyKey == idempotencyKey, cancellationToken);

    public Task<Vehicle?> FindVehicleByVinAsync(Vin vin, CancellationToken cancellationToken) =>
        dbContext.Vehicles.SingleOrDefaultAsync(vehicle => vehicle.Vin == vin, cancellationToken);

    public Task<VehicleAction?> FindOpenActionAsync(VehicleId vehicleId, CancellationToken cancellationToken) =>
        dbContext.VehicleActions.FirstOrDefaultAsync(
            action => action.VehicleId == vehicleId
                      && (action.Status == ActionStatus.Proposed || action.Status == ActionStatus.Approved),
            cancellationToken);

    public void Add(Vehicle vehicle) => dbContext.Vehicles.Add(vehicle);

    public void Add(ProcessedEvent processedEvent) => dbContext.ProcessedEvents.Add(processedEvent);

    public async Task<bool> TrySaveAsync(
        Func<VehicleId> vehicleId, ProcessedEvent processedEvent, ActionId? closedActionId, CancellationToken cancellationToken)
    {
        // Two saves in one transaction: a new vehicle only has its id after the first.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            processedEvent.RecordOutcome(vehicleId(), closedActionId);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            // A duplicate key or VIN, or an action changed underneath us: the other request won.
            await transaction.RollbackAsync(cancellationToken);
            dbContext.ChangeTracker.Clear();
            return false;
        }
    }
}
