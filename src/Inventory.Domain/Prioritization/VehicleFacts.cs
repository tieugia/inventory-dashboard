using Inventory.Domain.Actions;
using Inventory.Domain.Vehicles;

namespace Inventory.Domain.Prioritization;

public sealed record VehicleFacts(
    int AgeDays,
    int ThresholdDays,
    decimal CostPrice,
    decimal ListPrice,
    decimal HoldingCost,
    decimal DailyCost,
    decimal? ModelDaysSupply,
    ActionStatus? OpenActionStatus)
{
    public decimal GrossMargin => ListPrice - CostPrice;
    public decimal NetMargin => Aging.NetMargin(GrossMargin, HoldingCost);
    public bool IsAging => Aging.IsAging(AgeDays, ThresholdDays);
}
