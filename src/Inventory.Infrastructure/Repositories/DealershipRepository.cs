using Inventory.Application.Abstractions.Persistence;
using Inventory.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

internal sealed class DealershipRepository(InventoryDbContext dbContext) : IDealershipRepository
{
    public Task<Dealership?> GetByIdAsync(DealershipId dealershipId, CancellationToken cancellationToken) =>
        dbContext.Dealerships.SingleOrDefaultAsync(dealership => dealership.Id == dealershipId, cancellationToken);

    public Task<bool> ExistsAsync(DealershipId dealershipId, CancellationToken cancellationToken) =>
        dbContext.Dealerships.AnyAsync(dealership => dealership.Id == dealershipId, cancellationToken);
}
