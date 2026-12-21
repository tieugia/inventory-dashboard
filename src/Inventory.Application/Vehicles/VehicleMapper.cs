using Inventory.Application.Abstractions.Persistence;
using Inventory.Application.Vehicles.Insights;

namespace Inventory.Application.Vehicles;

internal static class VehicleMapper
{
    public static VehicleSummaryResponse ToSummaryResponse(VehicleRecord record, VehicleInsight insight)
    {
        var vehicle = record.Vehicle;
        return new VehicleSummaryResponse(
            vehicle.Id.Value,
            vehicle.Vin.Value,
            vehicle.DealershipId.Value,
            vehicle.Make,
            vehicle.Model,
            vehicle.Year,
            vehicle.Trim,
            vehicle.Status,
            vehicle.StockedOn,
            vehicle.SoldOn,
            insight.AgeDays,
            Aging.BucketLabel(insight.Bucket),
            insight.IsAging,
            insight.IsPriorModelYear,
            vehicle.CostPrice.Amount,
            vehicle.ListPrice.Amount,
            insight.HoldingCost,
            insight.DailyCost,
            insight.DailyInterest,
            insight.NetMargin,
            insight.DaysUntilMarginGone,
            insight.DaysAgingWithoutAction,
            insight.Priority.Score,
            InsightFormatter.FormatInstruction(insight),
            record.OpenAction is { } openAction
                ? new OpenActionResponse(openAction.Id.Value, openAction.Type, openAction.Status, openAction.Version, openAction.CreatedBy)
                : null);
    }
}
