using Inventory.Application.Abstractions.Persistence;
using Inventory.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

internal sealed class ActionReadRepository(InventoryDbContext dbContext) : IActionReadRepository
{
    public Task<VehicleAction?> GetByIdAsync(ActionId actionId, CancellationToken cancellationToken) =>
        dbContext.VehicleActions
            .AsNoTracking()
            .SingleOrDefaultAsync(action => action.Id == actionId, cancellationToken);

    public async Task<IReadOnlyList<VehicleAction>> ListByVehicleAsync(VehicleId vehicleId, CancellationToken cancellationToken) =>
        await dbContext.VehicleActions
            .AsNoTracking()
            .Where(action => action.VehicleId == vehicleId)
            .OrderByDescending(action => action.CreatedAt)
            .ThenByDescending(action => action.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ActionOutcome>> ListOutcomesAsync(DealershipId dealershipId, CancellationToken cancellationToken) =>
        await dbContext.VehicleActions
            .AsNoTracking()
            .Join(
                dbContext.Vehicles.AsNoTracking().Where(vehicle => vehicle.DealershipId == dealershipId),
                action => action.VehicleId,
                vehicle => vehicle.Id,
                (action, vehicle) => new ActionOutcome(
                    action.Type, action.Status, action.SuggestedType, action.UpdatedAt, vehicle.Status, vehicle.SoldOn))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ActionEvent>> ListEventsAsync(ActionId actionId, CancellationToken cancellationToken) =>
        await dbContext.ActionEvents
            .AsNoTracking()
            .Where(auditEvent => auditEvent.ActionId == actionId)
            .OrderBy(auditEvent => auditEvent.At)
            .ThenBy(auditEvent => auditEvent.Id)
            .ToListAsync(cancellationToken);
}
