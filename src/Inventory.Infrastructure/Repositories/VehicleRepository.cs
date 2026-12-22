using Inventory.Application.Abstractions.Persistence;
using Inventory.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

internal sealed class VehicleRepository(InventoryDbContext dbContext) : IVehicleRepository
{
    public Task<Vehicle?> GetByIdAsync(VehicleId vehicleId, CancellationToken cancellationToken) =>
        dbContext.Vehicles.SingleOrDefaultAsync(vehicle => vehicle.Id == vehicleId, cancellationToken);

    public Task<bool> ExistsAsync(VehicleId vehicleId, CancellationToken cancellationToken) =>
        dbContext.Vehicles.AnyAsync(vehicle => vehicle.Id == vehicleId, cancellationToken);

    public Task<ActionId?> GetOpenActionIdAsync(VehicleId vehicleId, CancellationToken cancellationToken) =>
        dbContext.VehicleActions
            .AsNoTracking()
            .Where(action => action.VehicleId == vehicleId
                             && (action.Status == ActionStatus.Proposed || action.Status == ActionStatus.Approved))
            .Select(action => (ActionId?)action.Id)
            .FirstOrDefaultAsync(cancellationToken);
}
