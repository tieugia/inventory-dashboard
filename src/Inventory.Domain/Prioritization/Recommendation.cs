using Inventory.Domain.Actions;

namespace Inventory.Domain.Prioritization;

public enum RecommendationReason
{
    PastDoubleThreshold,
    RetailNoLongerPays,
    FasterElsewhere,
    PriceReduction,
}

/// <summary>
/// Another dealership that could take the vehicle. <see cref="DaysSupplyAfterTransfer"/> is its days of supply
/// for the model once this unit, and every unit already on its way there, has arrived.
/// </summary>
public sealed record TransferCandidate(int DealershipId, decimal? DaysSupplyAfterTransfer);

public sealed record Recommendation(
    ActionType Type,
    RecommendationReason Reason,
    decimal? TargetPrice = null,
    decimal? ReductionPercentage = null,
    int? TargetDealershipId = null,
    decimal? RetailPriceAfterCut = null);
