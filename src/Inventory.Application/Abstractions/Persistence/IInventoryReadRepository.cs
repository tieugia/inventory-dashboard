namespace Inventory.Application.Abstractions.Persistence;

public interface IInventoryReadRepository
{
    Task<IReadOnlyList<Dealership>> ListDealershipsAsync(CancellationToken cancellationToken);
    Task<Dealership?> GetDealershipAsync(DealershipId dealershipId, CancellationToken cancellationToken);
    Task<VehicleSearchPage> SearchVehiclesAsync(
        VehicleFilter filter, StoredSort sort, int offset, int limit, CancellationToken cancellationToken);
    Task<IReadOnlyList<VehicleRecord>> ListVehiclesAsync(VehicleFilter filter, CancellationToken cancellationToken);
    Task<VehicleRecord?> GetVehicleAsync(VehicleId vehicleId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ModelSalesStats>> GetModelStatsAsync(DateOnly soldOnOrAfter, CancellationToken cancellationToken);
}

public sealed record VehicleSearchPage(IReadOnlyList<VehicleRecord> Items, int Total);

public sealed record VehicleFilter(
    DealershipId DealershipId,
    VehicleStatus? Status = VehicleStatus.InStock,
    string? Make = null,
    string? Model = null,
    DateOnly? StockedOnOrAfter = null,
    DateOnly? StockedOnOrBefore = null);

public enum StoredSortField
{
    StockedOn,
    ListPrice,
    CostPrice,
    Year,
    Make,
}

public sealed record StoredSort(StoredSortField Field, bool Descending);

public sealed record OpenActionRef(ActionId Id, ActionType Type, ActionStatus Status, int Version, string CreatedBy);

public sealed record VehicleRecord(Vehicle Vehicle, OpenActionRef? OpenAction);

/// <param name="InboundTransfers">Units of this model with an open (proposed or approved) transfer to this dealership.</param>
public sealed record ModelSalesStats(
    DealershipId DealershipId, string Make, string Model, int InStock, int SoldInWindow, int InboundTransfers = 0);
