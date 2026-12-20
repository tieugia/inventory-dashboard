using Inventory.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Database;

internal sealed class EfCoreUnitOfWork(InventoryDbContext dbContext) : IUnitOfWork
{
    public async Task<SaveChangesResult> SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return SaveChangesResult.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            dbContext.ChangeTracker.Clear();
            return SaveChangesResult.ConcurrencyConflict;
        }
        catch (DbUpdateException exception) when (dbContext.IsOpenActionConflict(exception))
        {
            dbContext.ChangeTracker.Clear();
            return SaveChangesResult.OpenActionConflict;
        }
    }
}
