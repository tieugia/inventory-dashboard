using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Abstractions.Persistence;
using Inventory.Application.Vehicles.Insights;

namespace Inventory.Application.Vehicles.GetVehicle;

public sealed class GetVehicleByIdQueryHandler(
    IInventoryReadRepository inventoryReads,
    TimeProvider clock) : IQueryHandler<GetVehicleByIdQuery, VehicleDetailResponse>
{
    public async Task<Result<VehicleDetailResponse>> HandleAsync(
        GetVehicleByIdQuery query, CancellationToken cancellationToken)
    {
        var vehicleId = new VehicleId(query.VehicleId);
        var record = await inventoryReads.GetVehicleAsync(vehicleId, cancellationToken);
        if (record is null)
            return VehicleErrors.NotFound(vehicleId);

        var dealership = await inventoryReads.GetDealershipAsync(record.Vehicle.DealershipId, cancellationToken)
                         ?? throw new InvalidOperationException($"Vehicle {query.VehicleId} points to a missing dealership.");

        var today = dealership.LocalToday(clock);
        var salesStats = await inventoryReads.GetModelStatsAsync(today.AddDays(-ModelStatsIndex.WindowDays), cancellationToken);
        var allDealerships = await inventoryReads.ListDealershipsAsync(cancellationToken);
        var modelStatsIndex = new ModelStatsIndex(salesStats, allDealerships);
        var dealershipStock = await inventoryReads.ListVehiclesAsync(new VehicleFilter(dealership.Id), cancellationToken);
        var insight = DealershipInsights.Build(dealershipStock, dealership, today, modelStatsIndex).For(record);
        var vehicle = record.Vehicle;

        return new VehicleDetailResponse(
            VehicleMapper.ToSummaryResponse(record, insight),
            insight.DailyHoldingCost,
            vehicle.ListPrice.Amount - vehicle.CostPrice.Amount,
            insight.ModelDaysSupply,
            dealership.AgingThresholdDays,
            InsightFormatter.FormatPriorityReasons(vehicle, dealership, insight),
            InsightFormatter.FormatRecommendation(vehicle, dealership, insight));
    }
}
