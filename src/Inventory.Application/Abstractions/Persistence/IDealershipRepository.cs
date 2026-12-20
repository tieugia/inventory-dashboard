namespace Inventory.Application.Abstractions.Persistence;

public interface IDealershipRepository
{
    Task<Dealership?> GetByIdAsync(DealershipId dealershipId, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(DealershipId dealershipId, CancellationToken cancellationToken);
}
