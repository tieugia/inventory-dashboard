using Inventory.SharedKernel;

namespace Inventory.Domain.Dealerships;

public static class DealershipErrors
{
    public static Error NotFound(DealershipId dealershipId) =>
        Error.NotFound("dealership_not_found", $"Dealership {dealershipId.Value} was not found.");

    public static Error TargetSameAsCurrent =>
        Error.Validation("targetDealershipId", "Must be a different dealership than the vehicle's own.");

    public static Error TargetNotFound(DealershipId dealershipId) =>
        Error.Validation("targetDealershipId", $"Dealership {dealershipId.Value} does not exist.");
}
