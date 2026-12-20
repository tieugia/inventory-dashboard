namespace Inventory.Application.Abstractions.Persistence;

public interface IActionRepository
{
    Task<VehicleAction?> GetByIdAsync(ActionId actionId, CancellationToken cancellationToken);
    void Add(VehicleAction action);
}
