namespace Inventory.Application.Abstractions.Persistence;

public enum SaveChangesResult
{
    Saved,
    ConcurrencyConflict,
    OpenActionConflict,
}

public interface IUnitOfWork
{
    Task<SaveChangesResult> SaveChangesAsync(CancellationToken cancellationToken);
}
