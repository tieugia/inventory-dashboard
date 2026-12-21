using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Abstractions.Persistence;
using Inventory.Application.Vehicles.Insights;

namespace Inventory.Application.Vehicles.GetActionQueue;

/// <summary>
/// The manager's work list. Only aging vehicles are in it, a small part of the stock, so they are scored,
/// ordered and paged here instead of in the browser.
/// </summary>
public sealed class GetActionQueueQueryHandler(
    IInventoryReadRepository inventoryReads,
    TimeProvider clock) : IQueryHandler<GetActionQueueQuery, ActionQueueResponse>
{
    public async Task<Result<ActionQueueResponse>> HandleAsync(GetActionQueueQuery query, CancellationToken cancellationToken)
    {
        var dealershipId = new DealershipId(query.DealershipId);
        var dealership = await inventoryReads.GetDealershipAsync(dealershipId, cancellationToken);
        if (dealership is null)
            return DealershipErrors.NotFound(dealershipId);

        var today = dealership.LocalToday(clock);
        var salesStats = await inventoryReads.GetModelStatsAsync(today.AddDays(-ModelStatsIndex.WindowDays), cancellationToken);
        var allDealerships = await inventoryReads.ListDealershipsAsync(cancellationToken);
        var modelStatsIndex = new ModelStatsIndex(salesStats, allDealerships);
        var dealershipStock = await inventoryReads.ListVehiclesAsync(new VehicleFilter(dealershipId), cancellationToken);
        var insights = DealershipInsights.Build(dealershipStock, dealership, today, modelStatsIndex);

        var agingVehicles = dealershipStock
            .Select(record => (Record: record, Insight: insights.For(record)))
            .Where(item => item.Insight.IsAging)
            .ToList();

        int CountAt(string stage) => agingVehicles.Count(item => ActionQueueStage.Of(item.Record.OpenAction?.Status) == stage);
        var counts = new ActionQueueStageCounts(
            agingVehicles.Count,
            CountAt(ActionQueueStage.NeedsAction),
            CountAt(ActionQueueStage.Proposed),
            CountAt(ActionQueueStage.Approved));

        var stage = ActionQueueStage.Normalize(query.Stage);
        var atStage = stage == ActionQueueStage.All
            ? agingVehicles
            : agingVehicles.Where(item => ActionQueueStage.Of(item.Record.OpenAction?.Status) == stage).ToList();

        var page = query.Page ?? 1;
        var pageSize = query.PageSize ?? Paging.DefaultPageSize;
        var pageItems = atStage
            .OrderByDescending(item => item.Insight.Priority.Score)
            .ThenByDescending(item => item.Insight.AgeDays)
            .ThenBy(item => item.Record.Vehicle.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(item => VehicleMapper.ToSummaryResponse(item.Record, item.Insight))
            .ToList();

        return new ActionQueueResponse(stage, new PagedResult<VehicleSummaryResponse>(pageItems, page, pageSize, atStage.Count), counts);
    }
}
