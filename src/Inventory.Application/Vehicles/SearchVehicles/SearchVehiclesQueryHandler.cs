using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Abstractions.Persistence;
using Inventory.Application.Vehicles.Insights;

namespace Inventory.Application.Vehicles.SearchVehicles;

public sealed class SearchVehiclesQueryHandler(
    IInventoryReadRepository inventoryReads,
    TimeProvider clock) : IQueryHandler<SearchVehiclesQuery, PagedResult<VehicleSummaryResponse>>
{
    public async Task<Result<PagedResult<VehicleSummaryResponse>>> HandleAsync(
        SearchVehiclesQuery query, CancellationToken cancellationToken)
    {
        var dealershipId = new DealershipId(query.DealershipId);
        var dealership = await inventoryReads.GetDealershipAsync(dealershipId, cancellationToken);
        if (dealership is null)
            return DealershipErrors.NotFound(dealershipId);

        var today = dealership.LocalToday(clock);
        var criteria = VehicleSearchCriteria.From(query, dealership, today);
        var (filter, sort, page, pageSize) = criteria;
        if (filter is null)
            return new PagedResult<VehicleSummaryResponse>([], page, pageSize, 0);

        var salesStats = await inventoryReads.GetModelStatsAsync(today.AddDays(-ModelStatsIndex.WindowDays), cancellationToken);
        var allDealerships = await inventoryReads.ListDealershipsAsync(cancellationToken);
        var modelStatsIndex = new ModelStatsIndex(salesStats, allDealerships);
        var dealershipStock = await inventoryReads.ListVehiclesAsync(new VehicleFilter(dealershipId), cancellationToken);
        var insights = DealershipInsights.Build(dealershipStock, dealership, today, modelStatsIndex);
        var offset = (page - 1) * pageSize;

        if (sort.Stored is { } storedSort)
        {
            var searchPage = await inventoryReads.SearchVehiclesAsync(filter, storedSort, offset, pageSize, cancellationToken);
            var summaries = searchPage.Items
                .Select(record => VehicleMapper.ToSummaryResponse(record, insights.For(record)))
                .ToList();
            return new PagedResult<VehicleSummaryResponse>(summaries, page, pageSize, searchPage.Total);
        }

        var matchingRecords = await inventoryReads.ListVehiclesAsync(filter, cancellationToken);
        var scoredVehicles = matchingRecords
            .Select(record => new ScoredVehicle(record, insights.For(record)))
            .ToList();

        var orderedVehicles = OrderScoredVehicles(scoredVehicles, sort);
        var pageItems = orderedVehicles
            .ThenBy(item => item.Record.Vehicle.Id)
            .Skip(offset)
            .Take(pageSize)
            .Select(item => VehicleMapper.ToSummaryResponse(item.Record, item.Insight))
            .ToList();

        return new PagedResult<VehicleSummaryResponse>(pageItems, page, pageSize, matchingRecords.Count);
    }

    private static IOrderedEnumerable<ScoredVehicle> OrderScoredVehicles(
        IReadOnlyList<ScoredVehicle> scoredVehicles, SortSpec sort) =>
        sort.Computed switch
        {
            ComputedSort.Priority => sort.Descending
                ? scoredVehicles.OrderByDescending(item => item.Insight.Priority.Score).ThenByDescending(item => item.Insight.AgeDays)
                : scoredVehicles.OrderBy(item => item.Insight.Priority.Score).ThenBy(item => item.Insight.AgeDays),
            _ => sort.Descending
                ? scoredVehicles.OrderByDescending(item => item.Insight.HoldingCost)
                : scoredVehicles.OrderBy(item => item.Insight.HoldingCost),
        };

    private sealed record ScoredVehicle(VehicleRecord Record, VehicleInsight Insight);
}
