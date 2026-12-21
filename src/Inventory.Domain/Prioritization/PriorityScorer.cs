namespace Inventory.Domain.Prioritization;

public static class PriorityScorer
{
    public const int AgeWeight = 40;
    public const int MarginWeight = 30;
    public const int SupplyWeight = 20;
    public const int NoActionWeight = 10;
    public const decimal SupplyCeilingDays = 180m;

    /// <summary>
    /// How urgently an aging vehicle needs a decision. Stock that is not aging scores 0:
    /// it needs no action yet, so it must never outrank a vehicle that does.
    /// </summary>
    public static PriorityResult Score(VehicleFacts facts, InventoryPolicy? policy = null)
    {
        policy ??= InventoryPolicy.Default;
        if (!facts.IsAging)
            return new PriorityResult(0, []);

        var daysOverThreshold = facts.AgeDays - facts.ThresholdDays;
        var agePoints = CalculatePoints(policy.AgeWeight, (decimal)daysOverThreshold / facts.ThresholdDays);
        var reasons = new List<PriorityReason> { new(PriorityReasonKind.Age, agePoints) };

        if (facts.HoldingCost > 0)
        {
            if (facts.GrossMargin <= 0)
            {
                reasons.Add(new(PriorityReasonKind.Margin, policy.MarginWeight));
            }
            else
            {
                var marginUsedRatio = facts.HoldingCost / facts.GrossMargin;
                reasons.Add(new(PriorityReasonKind.Margin, CalculatePoints(policy.MarginWeight, marginUsedRatio)));
            }
        }

        if (facts.ModelDaysSupply is null)
        {
            reasons.Add(new(PriorityReasonKind.SlowModel, policy.SupplyWeight));
        }
        else if (facts.ModelDaysSupply > 0)
        {
            var supplyPoints = CalculatePoints(policy.SupplyWeight, facts.ModelDaysSupply.Value / policy.SupplyCeilingDays);
            reasons.Add(new(PriorityReasonKind.SlowModel, supplyPoints));
        }

        if (facts.OpenActionStatus is null)
            reasons.Add(new(PriorityReasonKind.NoAction, policy.NoActionWeight));

        var orderedReasons = reasons
            .Where(reason => reason.Points > 0)
            .OrderByDescending(reason => reason.Points)
            .ToList();

        return new PriorityResult(Math.Min(100, orderedReasons.Sum(reason => reason.Points)), orderedReasons);
    }

    private static int CalculatePoints(int weight, decimal fraction) =>
        (int)Math.Round(weight * Math.Clamp(fraction, 0m, 1m), MidpointRounding.AwayFromZero);
}
