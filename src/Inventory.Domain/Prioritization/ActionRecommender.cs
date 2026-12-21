using Inventory.Domain.Actions;

namespace Inventory.Domain.Prioritization;

public static class ActionRecommender
{
    public const decimal SlowDaysSupply = 90m;
    public const decimal BaseReduction = 0.03m;
    public const decimal StepReduction = 0.01m;
    public const int StepDays = 15;
    public const decimal MaxReduction = 0.10m;

    /// <summary>How far ahead the retail path is costed: the price cut is assumed to sell the vehicle within this many days.</summary>
    public const int RetailHorizonDays = 30;

    public static Recommendation? Recommend(VehicleFacts facts, TransferCandidate? bestElsewhere)
    {
        if (!facts.IsAging) return null;

        if (facts.AgeDays >= 2 * facts.ThresholdDays)
            return new(ActionType.Wholesale, RecommendationReason.PastDoubleThreshold);

        // Looks forward only. Holding cost already paid is sunk and plays no part:
        // the question is whether selling retail from today can still earn anything.
        var reductionPercentage = SuggestedReduction(facts.AgeDays, facts.ThresholdDays);
        var targetPrice = Math.Max(facts.CostPrice, RoundDownToStep(facts.ListPrice * (1 - reductionPercentage), 50m));
        var holdingCostOverHorizon = facts.DailyHoldingCost * RetailHorizonDays;
        var retailNoLongerPays = new Recommendation(
            ActionType.Wholesale,
            RecommendationReason.RetailNoLongerPays,
            ReductionPercentage: reductionPercentage,
            RetailPriceAfterCut: targetPrice);

        // Even at today's list price the next month of holding cost takes the whole margin.
        if (facts.GrossMargin <= holdingCostOverHorizon)
            return retailNoLongerPays;

        var isSlowHere = facts.ModelDaysSupply is null || facts.ModelDaysSupply > SlowDaysSupply;
        if (isSlowHere && bestElsewhere is not null && HasRoomAndSellsMuchFaster(bestElsewhere, facts.ModelDaysSupply))
            return new(ActionType.Transfer, RecommendationReason.FasterElsewhere, TargetDealershipId: bestElsewhere.DealershipId);

        // The price cut needed to sell, plus the holding cost until it does, leaves nothing.
        if (targetPrice - facts.CostPrice <= holdingCostOverHorizon)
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
