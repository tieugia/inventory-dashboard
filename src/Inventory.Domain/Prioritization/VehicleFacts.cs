using Inventory.Domain.Actions;
using Inventory.Domain.Vehicles;

namespace Inventory.Domain.Prioritization;

public sealed record VehicleFacts(
    int AgeDays,
    int ThresholdDays,
    decimal CostPrice,
    decimal ListPrice,
    decimal HoldingCost,
    decimal DailyHoldingCost,
    decimal? ModelDaysSupply,
    ActionStatus? OpenActionStatus)
{
    public decimal GrossMargin => ListPrice - CostPrice;
    public bool IsAging => Aging.IsAging(AgeDays, ThresholdDays);
}
