namespace Inventory.Domain.Prioritization;

public static class PriorityScorer
{
    public const int AgeWeight = 40;
    public const int MarginWeight = 30;
    public const int SupplyWeight = 20;
    public const int NoActionWeight = 10;
    public const decimal SupplyCeilingDays = 180m;

    public static PriorityResult Score(VehicleFacts facts)
    {
        var reasons = new List<PriorityReason>();

        if (facts.IsAging)
        {
            var daysOverThreshold = facts.AgeDays - facts.ThresholdDays;
            var agePoints = CalculatePoints(AgeWeight, (decimal)daysOverThreshold / facts.ThresholdDays);
            reasons.Add(new(PriorityReasonKind.Age, agePoints));
        }

        if (facts.HoldingCost > 0)
        {
            if (facts.GrossMargin <= 0)
            {
                reasons.Add(new(PriorityReasonKind.Margin, MarginWeight));
            }
            else
            {
                var marginUsedRatio = facts.HoldingCost / facts.GrossMargin;
                reasons.Add(new(PriorityReasonKind.Margin, CalculatePoints(MarginWeight, marginUsedRatio)));
            }
        }

        if (facts.ModelDaysSupply is null)
        {
            reasons.Add(new(PriorityReasonKind.SlowModel, SupplyWeight));
        }
        else if (facts.ModelDaysSupply > 0)
        {
            var supplyPoints = CalculatePoints(SupplyWeight, facts.ModelDaysSupply.Value / SupplyCeilingDays);
            reasons.Add(new(PriorityReasonKind.SlowModel, supplyPoints));
        }

        if (facts.OpenActionStatus is null)
            reasons.Add(new(PriorityReasonKind.NoAction, NoActionWeight));

        var orderedReasons = reasons
            .Where(reason => reason.Points > 0)
            .OrderByDescending(reason => reason.Points)
            .ToList();

        return new PriorityResult(Math.Min(100, orderedReasons.Sum(reason => reason.Points)), orderedReasons);
    }

    private static int CalculatePoints(int weight, decimal fraction) =>
        (int)Math.Round(weight * Math.Clamp(fraction, 0m, 1m), MidpointRounding.AwayFromZero);
}
