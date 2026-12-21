using Inventory.Domain.Actions;

namespace Inventory.Domain.Prioritization;

public static class ActionRecommender
{
    public const decimal SlowDaysSupply = 90m;
    public const decimal BaseReduction = 0.03m;
    public const decimal StepReduction = 0.01m;
    public const int StepDays = 15;
    public const decimal MaxReduction = 0.10m;

    public static Recommendation? Recommend(VehicleFacts facts, TransferCandidate? bestElsewhere)
    {
        if (!facts.IsAging) return null;

        if (facts.AgeDays >= 2 * facts.ThresholdDays)
            return new(ActionType.Wholesale, RecommendationReason.PastDoubleThreshold);

        if (facts.GrossMargin <= 0 || facts.HoldingCost >= facts.GrossMargin)
            return new(ActionType.Wholesale, RecommendationReason.MarginExhausted);

        var isSlowHere = facts.ModelDaysSupply is null || facts.ModelDaysSupply > SlowDaysSupply;
        if (isSlowHere && bestElsewhere is not null && HasRoomAndSellsMuchFaster(bestElsewhere, facts.ModelDaysSupply))
            return new(ActionType.Transfer, RecommendationReason.FasterElsewhere, TargetDealershipId: bestElsewhere.DealershipId);

        var reductionPercentage = SuggestedReduction(facts.AgeDays, facts.ThresholdDays);
        var targetPrice = Math.Max(facts.CostPrice, RoundDownToStep(facts.ListPrice * (1 - reductionPercentage), 50m));
        return new(ActionType.PriceReduction, RecommendationReason.PriceReduction, TargetPrice: targetPrice, ReductionPercentage: reductionPercentage);
    }

    public static decimal SuggestedReduction(int ageDays, int thresholdDays)
    {
        var stepsPastThreshold = Math.Max(0, ageDays - thresholdDays) / StepDays;
        return Math.Min(MaxReduction, BaseReduction + stepsPastThreshold * StepReduction);
    }

    // The receiving dealership must still be below the slow line after it takes the unit,
    // otherwise the transfer only moves the aging problem somewhere else.
    private static bool HasRoomAndSellsMuchFaster(TransferCandidate candidate, decimal? localDaysSupply) =>
        candidate.DaysSupplyAfterTransfer is { } supplyAfterTransfer
        && supplyAfterTransfer < SlowDaysSupply
        && (localDaysSupply is null || supplyAfterTransfer <= localDaysSupply / 2);

    private static decimal RoundDownToStep(decimal value, decimal step) =>
        Math.Floor(value / step) * step;
}
