using Inventory.Application.Abstractions.Persistence;

namespace Inventory.Application.Vehicles.Insights;

/// <summary>
/// Insights for one dealership's stock, worked out together so that transfer suggestions share the room
/// at the receiving dealership: the oldest vehicle without a plan is offered a slot first, and each
/// suggested transfer leaves less room for the next vehicle of the same model.
/// </summary>
public sealed class DealershipInsights
{
    private readonly Dictionary<VehicleId, VehicleInsight> _insightsByVehicle = [];
    private readonly Dealership _dealership;
    private readonly DateOnly _today;
    private readonly ModelStatsIndex _modelStatsIndex;

    private DealershipInsights(Dealership dealership, DateOnly today, ModelStatsIndex modelStatsIndex)
    {
        _dealership = dealership;
        _today = today;
        _modelStatsIndex = modelStatsIndex;
    }

    public static DealershipInsights Build(
        IEnumerable<VehicleRecord> stock, Dealership dealership, DateOnly today, ModelStatsIndex modelStatsIndex)
    {
        var insights = new DealershipInsights(dealership, today, modelStatsIndex);

        // Vehicles that already have a plan are looked at last: they see how much room is left but take none.
        var allocationOrder = stock
            .Where(record => record.Vehicle.Status == VehicleStatus.InStock)
            .OrderBy(record => record.OpenAction is not null)
            .ThenBy(record => record.Vehicle.StockedOn)
            .ThenBy(record => record.Vehicle.Id);

        foreach (var record in allocationOrder)
        {
            var insight = InsightCalculator.For(record, dealership, today, modelStatsIndex);
            insights._insightsByVehicle[record.Vehicle.Id] = insight;

            if (record.OpenAction is null
                && insight.Recommendation is { Type: ActionType.Transfer, TargetDealershipId: { } targetDealershipId })
            {
                modelStatsIndex.ReserveTransferSlot(new DealershipId(targetDealershipId), record.Vehicle.Make, record.Vehicle.Model);
            }
        }

        return insights;
    }

    public VehicleInsight For(VehicleRecord record) =>
        _insightsByVehicle.TryGetValue(record.Vehicle.Id, out var insight)
            ? insight
            : InsightCalculator.For(record, _dealership, _today, _modelStatsIndex);
}
