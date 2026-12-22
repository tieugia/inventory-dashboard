using Inventory.Application.Abstractions.Persistence;
using Inventory.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

internal sealed class InventoryReadRepository(InventoryDbContext dbContext) : IInventoryReadRepository
{
    public async Task<IReadOnlyList<Dealership>> ListDealershipsAsync(CancellationToken cancellationToken) =>
        await dbContext.Dealerships
            .AsNoTracking()
            .OrderBy(dealership => dealership.Id)
            .ToListAsync(cancellationToken);

    public Task<Dealership?> GetDealershipAsync(DealershipId dealershipId, CancellationToken cancellationToken) =>
        dbContext.Dealerships
            .AsNoTracking()
            .SingleOrDefaultAsync(dealership => dealership.Id == dealershipId, cancellationToken);

    public async Task<VehicleSearchPage> SearchVehiclesAsync(
        VehicleFilter filter, StoredSort sort, int offset, int limit, CancellationToken cancellationToken)
    {
        var baseQuery = ApplyFilter(dbContext.Vehicles.AsNoTracking(), filter);
        var total = await baseQuery.CountAsync(cancellationToken);
        var rows = await AttachOpenAction(ApplySort(baseQuery, sort).Skip(offset).Take(limit))
            .ToListAsync(cancellationToken);

        return new VehicleSearchPage(rows.Select(MapToRecord).ToList(), total);
    }

    public async Task<IReadOnlyList<VehicleRecord>> ListVehiclesAsync(
        VehicleFilter filter, CancellationToken cancellationToken)
    {
        var rows = await AttachOpenAction(ApplyFilter(dbContext.Vehicles.AsNoTracking(), filter))
            .ToListAsync(cancellationToken);
        return rows.Select(MapToRecord).ToList();
    }

    public async Task<VehicleRecord?> GetVehicleAsync(VehicleId vehicleId, CancellationToken cancellationToken)
    {
        var row = await AttachOpenAction(dbContext.Vehicles.AsNoTracking().Where(vehicle => vehicle.Id == vehicleId))
            .SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : MapToRecord(row);
    }

    public async Task<IReadOnlyList<ModelSalesStats>> GetModelStatsAsync(
        DateOnly soldOnOrAfter, CancellationToken cancellationToken)
    {
        var rows = await dbContext.Vehicles
            .AsNoTracking()
            .Where(vehicle => vehicle.Status == VehicleStatus.InStock
                              || (vehicle.Status == VehicleStatus.Sold && vehicle.SoldOn >= soldOnOrAfter))
            .GroupBy(vehicle => new { vehicle.DealershipId, vehicle.Make, vehicle.Model })
            .Select(group => new ModelSalesStats(
                group.Key.DealershipId,
                group.Key.Make,
                group.Key.Model,
                group.Count(vehicle => vehicle.Status == VehicleStatus.InStock),
                group.Count(vehicle => vehicle.Status == VehicleStatus.Sold)))
            .ToListAsync(cancellationToken);

        var inboundTransfers = await (
                from action in dbContext.VehicleActions.AsNoTracking()
                join vehicle in dbContext.Vehicles.AsNoTracking() on action.VehicleId equals vehicle.Id
                where action.Type == ActionType.Transfer
                      && (action.Status == ActionStatus.Proposed || action.Status == ActionStatus.Approved)
                      && action.TargetDealershipId != null
                      && vehicle.Status == VehicleStatus.InStock
                select new { action.TargetDealershipId, vehicle.Make, vehicle.Model })
            .ToListAsync(cancellationToken);

        if (inboundTransfers.Count == 0) return rows;

        var inboundByModel = inboundTransfers
            .GroupBy(transfer => ModelKey(transfer.TargetDealershipId!.Value, transfer.Make, transfer.Model))
            .ToDictionary(group => group.Key, group => group.Count());

        return rows
            .Select(stats => inboundByModel.TryGetValue(ModelKey(stats.DealershipId, stats.Make, stats.Model), out var units)
                ? stats with { InboundTransfers = units }
                : stats)
            .ToList();
    }

    private static (DealershipId, string, string) ModelKey(DealershipId dealershipId, string make, string model) =>
        (dealershipId, make.Trim().ToUpperInvariant(), model.Trim().ToUpperInvariant());

    private static IQueryable<Vehicle> ApplyFilter(IQueryable<Vehicle> query, VehicleFilter filter)
    {
        query = query.Where(vehicle => vehicle.DealershipId == filter.DealershipId);
        if (filter.Status is { } status) query = query.Where(vehicle => vehicle.Status == status);
        if (filter.Make is { } make) query = query.Where(vehicle => vehicle.Make == make);
        if (filter.Model is { } model) query = query.Where(vehicle => vehicle.Model == model);
        if (filter.StockedOnOrAfter is { } stockedOnOrAfter) query = query.Where(vehicle => vehicle.StockedOn >= stockedOnOrAfter);
        if (filter.StockedOnOrBefore is { } stockedOnOrBefore) query = query.Where(vehicle => vehicle.StockedOn <= stockedOnOrBefore);
        return query;
    }

    private static IQueryable<Vehicle> ApplySort(IQueryable<Vehicle> query, StoredSort sort)
    {
        var ordered = sort switch
        {
            { Field: StoredSortField.StockedOn, Descending: false } => query.OrderBy(vehicle => vehicle.StockedOn),
            { Field: StoredSortField.StockedOn, Descending: true } => query.OrderByDescending(vehicle => vehicle.StockedOn),
            { Field: StoredSortField.ListPrice, Descending: false } => query.OrderBy(vehicle => vehicle.ListPrice),
            { Field: StoredSortField.ListPrice, Descending: true } => query.OrderByDescending(vehicle => vehicle.ListPrice),
            { Field: StoredSortField.CostPrice, Descending: false } => query.OrderBy(vehicle => vehicle.CostPrice),
            { Field: StoredSortField.CostPrice, Descending: true } => query.OrderByDescending(vehicle => vehicle.CostPrice),
            { Field: StoredSortField.Year, Descending: false } => query.OrderBy(vehicle => vehicle.Year),
            { Field: StoredSortField.Year, Descending: true } => query.OrderByDescending(vehicle => vehicle.Year),
            { Field: StoredSortField.Make, Descending: false } => query.OrderBy(vehicle => vehicle.Make).ThenBy(vehicle => vehicle.Model),
            { Field: StoredSortField.Make, Descending: true } => query.OrderByDescending(vehicle => vehicle.Make).ThenByDescending(vehicle => vehicle.Model),
            _ => throw new ArgumentOutOfRangeException(nameof(sort)),
        };
        return ordered.ThenBy(vehicle => vehicle.Id);
    }

    private sealed record VehicleWithOpenActionRow(Vehicle Vehicle, VehicleAction? OpenAction);

    private IQueryable<VehicleWithOpenActionRow> AttachOpenAction(IQueryable<Vehicle> query) =>
        query.Select(vehicle => new VehicleWithOpenActionRow(
            vehicle,
            dbContext.VehicleActions.FirstOrDefault(action =>
                action.VehicleId == vehicle.Id
                && (action.Status == ActionStatus.Proposed || action.Status == ActionStatus.Approved))));

    private static VehicleRecord MapToRecord(VehicleWithOpenActionRow row) => new(
        row.Vehicle,
        row.OpenAction is { } openAction
            ? new OpenActionRef(openAction.Id, openAction.Type, openAction.Status, openAction.Version, openAction.CreatedBy)
            : null);
}
