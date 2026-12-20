using Inventory.Domain.Actions;

namespace Inventory.Domain.Prioritization;

public enum RecommendationReason
{
    PastDoubleThreshold,
    MarginExhausted,
    FasterElsewhere,
    PriceReduction,
}

public sealed record TransferCandidate(int DealershipId, decimal? DaysSupply);

public sealed record Recommendation(
    ActionType Type,
    RecommendationReason Reason,
    decimal? TargetPrice = null,
    decimal? ReductionPercentage = null,
    int? TargetDealershipId = null);
