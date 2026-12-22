using Inventory.Application.Abstractions.Persistence;
using Inventory.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

internal sealed class ActionRepository(InventoryDbContext dbContext) : IActionRepository
{
    public Task<VehicleAction?> GetByIdAsync(ActionId actionId, CancellationToken cancellationToken) =>
        dbContext.VehicleActions.SingleOrDefaultAsync(action => action.Id == actionId, cancellationToken);

    public void Add(VehicleAction action) => dbContext.VehicleActions.Add(action);
}
