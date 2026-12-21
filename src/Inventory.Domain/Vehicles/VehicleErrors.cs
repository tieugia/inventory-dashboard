using Inventory.SharedKernel;

namespace Inventory.Domain.Vehicles;

public static class VehicleErrors
{
    public static Error NotFound(VehicleId vehicleId) =>
        Error.NotFound("vehicle_not_found", $"Vehicle {vehicleId.Value} was not found.");

    public static Error NotInStock(VehicleId vehicleId) =>
        Error.BusinessRule("vehicle_not_in_stock", $"Vehicle {vehicleId.Value} has left stock; actions apply to stock only.");

    public static Error NotAging(VehicleId vehicleId, int ageDays, int thresholdDays) =>
        Error.BusinessRule(
            "vehicle_not_aging",
            $"Vehicle {vehicleId.Value} is {ageDays} days in stock; actions can be logged once it is older than {thresholdDays} days.",
            details: new Dictionary<string, object?>
            {
                ["ageDays"] = ageDays,
                ["agingThresholdDays"] = thresholdDays,
            });

    public static Error TargetPriceNotBelowList(Money listPrice) =>
        Error.Validation("targetPrice", $"Must be below the current list price of {listPrice.Amount}.");
}
