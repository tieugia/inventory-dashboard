using Inventory.Domain.Actions;
using Inventory.Domain.Vehicles;

namespace Inventory.Domain.Prioritization;

public static class ActionRecommender
{
    public const decimal SlowDaysSupply = 90m;
    public const decimal BaseReduction = 0.03m;
    public const decimal StepReduction = Aging.PriceStepReduction;
    public const int StepDays = Aging.PriceStepDays;
    public const decimal MaxReduction = 0.10m;

    /// <summary>Wholesale when the daily cost will have used up the remaining margin within this many days.</summary>
    public const int RetailHorizonDays = 30;

    public static Recommendation? Recommend(VehicleFacts facts, TransferCandidate? bestElsewhere)
    {
        if (!facts.IsAging) return null;

        if (facts.AgeDays >= 2 * facts.ThresholdDays)
            return new(ActionType.Wholesale, RecommendationReason.PastDoubleThreshold);

        // Looks forward: at today's daily cost (interest plus price erosion), is the margin that is
        // still left gone within a month? Then one more month of trying to sell retail earns nothing.
        var reductionPercentage = SuggestedReduction(facts.AgeDays, facts.ThresholdDays);
        var targetPrice = Math.Max(facts.CostPrice, RoundDownToStep(facts.ListPrice * (1 - reductionPercentage), 50m));
        var retailNoLongerPays = new Recommendation(
            ActionType.Wholesale,
            RecommendationReason.RetailNoLongerPays,
            ReductionPercentage: reductionPercentage,
            RetailPriceAfterCut: targetPrice);

        if (Aging.DaysUntilMarginGone(facts.NetMargin, facts.DailyCost) is { } daysLeft && daysLeft <= RetailHorizonDays)
            return retailNoLongerPays;

        var isSlowHere = facts.ModelDaysSupply is null || facts.ModelDaysSupply > SlowDaysSupply;
        if (isSlowHere && bestElsewhere is not null && HasRoomAndSellsMuchFaster(bestElsewhere, facts.ModelDaysSupply))
            return new(ActionType.Transfer, RecommendationReason.FasterElsewhere, TargetDealershipId: bestElsewhere.DealershipId);

        // The price cut needed to sell would leave nothing over cost.
        if (targetPrice <= facts.CostPrice)
            return retailNoLongerPays;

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
