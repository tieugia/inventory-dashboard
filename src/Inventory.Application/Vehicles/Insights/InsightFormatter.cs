using System.Globalization;

namespace Inventory.Application.Vehicles.Insights;

public static class InsightFormatter
{
    private static readonly CultureInfo InvariantCulture = CultureInfo.InvariantCulture;

    public static IReadOnlyList<PriorityReasonResponse> FormatPriorityReasons(
        Vehicle vehicle, Dealership dealership, VehicleInsight insight) =>
        insight.Priority.Reasons
            .Select(reason => new PriorityReasonResponse(
                FormatReasonCode(reason.Kind),
                reason.Points,
                FormatPriorityMessage(reason.Kind, vehicle, dealership, insight)))
            .ToList();

    public static RecommendationResponse? FormatRecommendation(
        Vehicle vehicle, Dealership dealership, VehicleInsight insight)
    {
        if (insight.Recommendation is not { } recommendation) return null;

        var transfer = recommendation.Reason == RecommendationReason.FasterElsewhere
            ? insight.TransferOption
            : null;

        var rationale = recommendation.Reason switch
        {
            RecommendationReason.PastDoubleThreshold =>
                $"In stock {insight.AgeDays} days (twice the {dealership.AgingThresholdDays}-day threshold). Retail recovery is unlikely; wholesale to stop the interest.",
            RecommendationReason.RetailNoLongerPays =>
                $"Selling retail would take a {FormatPercent(recommendation.ReductionPercentage!.Value)}% price cut to {MoneyFormat.Whole(recommendation.RetailPriceAfterCut!.Value)}, leaving {MoneyFormat.Whole(RetailMarginAfterCut(vehicle, recommendation))} over cost. {FormatRunway(insight)} Retail no longer pays from here, so wholesale to stop the cost.",
            RecommendationReason.FasterElsewhere => FormatTransferRationale(vehicle, insight, transfer!, dealership.Policy),
            RecommendationReason.PriceReduction =>
                $"Reduce price by {Math.Round(recommendation.ReductionPercentage!.Value * 100).ToString("0", InvariantCulture)}% to {MoneyFormat.Whole(recommendation.TargetPrice!.Value)} to move the unit before more margin is lost.",
            _ => throw new ArgumentOutOfRangeException(nameof(insight), recommendation.Reason, "Unknown recommendation reason."),
        };

        return new RecommendationResponse(
            recommendation.Type,
            FormatInstruction(insight)!,
            rationale,
            FormatExpectedImpact(vehicle, insight, recommendation, transfer, dealership.Policy),
            recommendation.TargetPrice,
            recommendation.TargetDealershipId,
            transfer?.DealershipName,
            dealership.Policy.Version);
    }

    public static string? FormatInstruction(VehicleInsight insight)
    {
        if (insight.Recommendation is not { } recommendation) return null;

        return recommendation.Reason switch
        {
            RecommendationReason.PastDoubleThreshold =>
                $"Wholesale now to stop ${MoneyFormat.Cents(insight.DailyCost)}/day of cost after {insight.AgeDays} days in stock.",
            RecommendationReason.RetailNoLongerPays =>
                $"Wholesale now: ${MoneyFormat.Whole(Math.Max(0, insight.NetMargin))} of margin is left and waiting costs ${MoneyFormat.Cents(insight.DailyCost)}/day, so retail no longer pays.",
            RecommendationReason.FasterElsewhere =>
                $"Transfer to {insight.TransferOption!.DealershipName}: {FormatDays(insight.TransferOption.DaysSupply!.Value)} days of supply there, {FormatDays(insight.TransferOption.DaysSupplyAfterTransfer!.Value)} after this unit arrives ({FormatLocalSupply(insight)}).",
            RecommendationReason.PriceReduction =>
                $"Cut the price {FormatPercent(recommendation.ReductionPercentage!.Value)}% to ${MoneyFormat.Whole(recommendation.TargetPrice!.Value)}.",
            _ => throw new ArgumentOutOfRangeException(nameof(insight), recommendation.Reason, "Unknown recommendation reason."),
        };
    }

    /// <summary>What the suggested action is expected to change, in numbers, and what the estimate leaves out.</summary>
    private static string FormatExpectedImpact(
        Vehicle vehicle, VehicleInsight insight, Recommendation recommendation, TransferOption? transfer, InventoryPolicy policy)
    {
        var dailyCost = MoneyFormat.Cents(insight.DailyCost);
        switch (recommendation.Type)
        {
            case ActionType.PriceReduction:
                var targetPrice = recommendation.TargetPrice!.Value;
                var marginGivenUp = vehicle.ListPrice.Amount - targetPrice;
                var marginAfterCut = targetPrice - vehicle.CostPrice.Amount;
                return $"Gives up ${MoneyFormat.Whole(marginGivenUp)} of margin and leaves ${MoneyFormat.Whole(marginAfterCut)} at the new price. " +
                       $"Selling stops ${dailyCost}/day of interest and price erosion: about ${MoneyFormat.Whole(CostOverHorizon(insight, policy))} more if it takes {policy.RetailHorizonDays} days.";

            case ActionType.Transfer:
                return $"Days of supply for this unit: {FormatLocalSupply(insight)}, {FormatDays(transfer!.DaysSupplyAfterTransfer!.Value)} at {transfer.DealershipName} after it arrives. " +
                       $"Until it sells it still costs ${dailyCost}/day. Transfer cost and time in transit are not modelled.";

            default:
                return $"Stops ${dailyCost}/day of interest and price erosion and frees ${MoneyFormat.Whole(vehicle.CostPrice.Amount)} of floorplan credit. " +
                       $"The wholesale price is not modelled: compare the auction offer with the cost price of ${MoneyFormat.Whole(vehicle.CostPrice.Amount)}.";
        }
    }

    private static decimal RetailMarginAfterCut(Vehicle vehicle, Recommendation recommendation) =>
        Math.Max(0, recommendation.RetailPriceAfterCut!.Value - vehicle.CostPrice.Amount);

    private static decimal CostOverHorizon(VehicleInsight insight, InventoryPolicy policy) =>
        insight.DailyCost * policy.RetailHorizonDays;

    private static string FormatRunway(VehicleInsight insight) =>
        $"At {MoneyFormat.Cents(insight.DailyCost)} a day of interest and price erosion, the {MoneyFormat.Whole(Math.Max(0, insight.NetMargin))} of margin still left is gone in {insight.DaysUntilMarginGone ?? 0} days.";

    private static string FormatLocalSupply(VehicleInsight insight) => insight.ModelDaysSupply is null
        ? "no sales here in 90 days"
        : $"{FormatDays(insight.ModelDaysSupply.Value)} here";

    private static string FormatDays(decimal days) => days.ToString("0.#", InvariantCulture);

    private static string FormatPercent(decimal fraction) => Math.Round(fraction * 100).ToString("0", InvariantCulture);

    private static string FormatReasonCode(PriorityReasonKind kind) => kind switch
    {
        PriorityReasonKind.Age => "age",
        PriorityReasonKind.Margin => "margin",
        PriorityReasonKind.SlowModel => "slow_model",
        PriorityReasonKind.NoAction => "no_action",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private static string FormatPriorityMessage(
        PriorityReasonKind kind, Vehicle vehicle, Dealership dealership, VehicleInsight insight)
    {
        switch (kind)
        {
            case PriorityReasonKind.Age:
                var daysOverThreshold = insight.AgeDays - dealership.AgingThresholdDays;
                return $"In stock {insight.AgeDays} days, {daysOverThreshold} past the {dealership.AgingThresholdDays}-day threshold.";

            case PriorityReasonKind.Margin:
                var grossMargin = vehicle.ListPrice.Amount - vehicle.CostPrice.Amount;
                if (grossMargin <= 0)
                {
                    var dailyLoss = insight.HoldingCost / Math.Max(1, insight.AgeDays);
                    return $"List price {MoneyFormat.Whole(vehicle.ListPrice.Amount)} is at or below cost {MoneyFormat.Whole(vehicle.CostPrice.Amount)}; every day adds {MoneyFormat.Whole(dailyLoss)} of pure loss.";
                }
                var marginUsedPct = Math.Round(insight.HoldingCost / grossMargin * 100).ToString("0", InvariantCulture);
                return $"Floorplan interest of {MoneyFormat.Whole(insight.HoldingCost)} has used {marginUsedPct}% of the {MoneyFormat.Whole(grossMargin)} gross margin.";

            case PriorityReasonKind.SlowModel:
                return insight.ModelDaysSupply is null
                    ? $"No {vehicle.Make} {vehicle.Model} sold at this dealership in the last 90 days."
                    : $"{insight.ModelDaysSupply.Value.ToString("0.#", InvariantCulture)} days of supply for {vehicle.Make} {vehicle.Model} ({insight.ModelSoldLast90Days} sold in 90 days).";

            case PriorityReasonKind.NoAction:
                return "No action is open for this vehicle yet.";

            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown priority reason kind.");
        }
    }

    private static string FormatTransferRationale(Vehicle vehicle, VehicleInsight insight, TransferOption transfer, InventoryPolicy policy)
    {
        var localSupplyDescription = insight.ModelDaysSupply is null
            ? "no sales here in 90 days"
            : $"{insight.ModelDaysSupply.Value.ToString("0.#", InvariantCulture)} days of supply here";
        return $"{vehicle.Make} {vehicle.Model} is slow at this dealership ({localSupplyDescription}) but {transfer.DealershipName} has {FormatDays(transfer.DaysSupply!.Value)} days of supply ({transfer.SoldLast90Days} sold in 90 days) and stays below {FormatDays(policy.SlowDaysSupply)} at {FormatDays(transfer.DaysSupplyAfterTransfer!.Value)} once this unit and the transfers already planned arrive.";
    }
}
