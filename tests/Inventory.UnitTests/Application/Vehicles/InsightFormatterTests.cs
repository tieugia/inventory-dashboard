using Inventory.Application.Vehicles.Insights;

namespace Inventory.UnitTests.Application.Vehicles;

public class InsightFormatterTests
{
    private static readonly Dealership Dealer = Dealership.Create(
        name: "Central Motors",
        timeZone: "UTC",
        agingThresholdDays: 90,
        floorplanRate: 0.10m,
        id: new DealershipId(1));

    private static Vehicle Car(decimal cost = 30_000m, decimal list = 33_000m) => Vehicle.Create(
        vin: Vin.From("VIN00000000000001"),
        dealershipId: new DealershipId(1),
        make: "Ford",
        model: "Ranger",
        year: 2025,
        stockedOn: new DateOnly(2026, 3, 2),
        costPrice: Money.From(cost),
        listPrice: Money.From(list),
        id: new VehicleId(1));

    private static VehicleInsight Insight(
        int ageDays = 120,
        decimal holdingCost = 1_500m,
        decimal? daysSupply = 60m,
        int soldLast90Days = 6,
        PriorityResult? priority = null,
        Recommendation? recommendation = null,
        TransferOption? transferOption = null) => new(
        ageDays,
        Aging.BucketOf(ageDays),
        Aging.IsAging(ageDays, Dealer.AgingThresholdDays),
        holdingCost,
        Aging.DailyHoldingCost(30_000m, Dealer.FloorplanRate),
        3_000m - holdingCost,
        Aging.DaysUntilMarginGone(3_000m - holdingCost, Aging.DailyHoldingCost(30_000m, Dealer.FloorplanRate)),
        daysSupply,
        soldLast90Days,
        priority ?? new PriorityResult(0, []),
        recommendation,
        transferOption);

    [Fact]
    public void Formats_all_priority_reason_kinds_with_expected_codes_and_messages()
    {
        var insight = Insight(
            ageDays: 120,
            holdingCost: 1_500m,
            daysSupply: 60m,
            soldLast90Days: 6,
            priority: new PriorityResult(75,
            [
                new PriorityReason(PriorityReasonKind.Age, 13),
                new PriorityReason(PriorityReasonKind.Margin, 15),
                new PriorityReason(PriorityReasonKind.SlowModel, 7),
                new PriorityReason(PriorityReasonKind.NoAction, 10),
            ]));

        var formatted = InsightFormatter.FormatPriorityReasons(Car(), Dealer, insight);

        Assert.Equal(["age", "margin", "slow_model", "no_action"], formatted.Select(reason => reason.Code));
        Assert.Equal("In stock 120 days, 30 past the 90-day threshold.", formatted[0].Message);
        Assert.Equal("Floorplan interest of 1,500 has used 50% of the 3,000 gross margin.", formatted[1].Message);
        Assert.Equal("60 days of supply for Ford Ranger (6 sold in 90 days).", formatted[2].Message);
        Assert.Equal("No action is open for this vehicle yet.", formatted[3].Message);
    }

    [Fact]
    public void Formats_below_cost_margin_and_no_sales_messages()
    {
        var insight = Insight(
            ageDays: 100,
            holdingCost: 1_000m,
            daysSupply: null,
            soldLast90Days: 0,
            priority: new PriorityResult(50,
            [
                new PriorityReason(PriorityReasonKind.Margin, 30),
                new PriorityReason(PriorityReasonKind.SlowModel, 20),
            ]));

        var formatted = InsightFormatter.FormatPriorityReasons(Car(cost: 30_000m, list: 29_500m), Dealer, insight);

        Assert.Equal("List price 29,500 is at or below cost 30,000; every day adds 10 of pure loss.", formatted[0].Message);
        Assert.Equal("No Ford Ranger sold at this dealership in the last 90 days.", formatted[1].Message);
    }

    [Fact]
    public void Formats_past_double_threshold_recommendation()
    {
        var insight = Insight(
            ageDays: 180,
            recommendation: new Recommendation(ActionType.Wholesale, RecommendationReason.PastDoubleThreshold));

        var formatted = InsightFormatter.FormatRecommendation(Car(), Dealer, insight);

        Assert.Equal(ActionType.Wholesale, formatted!.Type);
        Assert.Equal("In stock 180 days (twice the 90-day threshold). Retail recovery is unlikely; wholesale to stop the interest.", formatted.Rationale);
        Assert.StartsWith("Wholesale now to stop $", formatted.Instruction);
        Assert.EndsWith("/day of interest after 180 days in stock.", formatted.Instruction);
    }

    [Fact]
    public void Formats_margin_exhausted_recommendation()
    {
        var insight = Insight(
            holdingCost: 3_000m,
            recommendation: new Recommendation(ActionType.Wholesale, RecommendationReason.MarginExhausted));

        var formatted = InsightFormatter.FormatRecommendation(Car(), Dealer, insight);

        Assert.Equal("Holding cost 3,000 has already consumed the 3,000 margin. Wholesale to cap the loss.", formatted!.Rationale);
        Assert.Equal("Wholesale now: $3,000 of interest has used up the margin.", formatted.Instruction);
    }

    [Fact]
    public void Formats_transfer_recommendation_with_destination_dealership_name()
    {
        var transfer = new TransferOption(2, "Northside Motors", 20m, 9, 30m);
        var insight = Insight(
            daysSupply: 150m,
            recommendation: new Recommendation(ActionType.Transfer, RecommendationReason.FasterElsewhere, TargetDealershipId: 2),
            transferOption: transfer);

        var formatted = InsightFormatter.FormatRecommendation(Car(), Dealer, insight);

        Assert.Equal(ActionType.Transfer, formatted!.Type);
        Assert.Equal(2, formatted.TargetDealershipId);
        Assert.Equal("Northside Motors", formatted.TargetDealershipName);
        Assert.Equal("Ford Ranger is slow at this dealership (150 days of supply here) but Northside Motors has 20 days of supply (9 sold in 90 days) and stays below 90 at 30 once this unit and the transfers already planned arrive.", formatted.Rationale);
        Assert.Equal("Transfer to Northside Motors: 20 days of supply there, 30 after this unit arrives (150 here).", formatted.Instruction);
    }

    [Fact]
    public void Formats_transfer_recommendation_when_no_local_sales()
    {
        var transfer = new TransferOption(2, "Northside Motors", 20m, 9, 30m);
        var insight = Insight(
            daysSupply: null,
            recommendation: new Recommendation(ActionType.Transfer, RecommendationReason.FasterElsewhere, TargetDealershipId: 2),
            transferOption: transfer);

        var formatted = InsightFormatter.FormatRecommendation(Car(), Dealer, insight);

        Assert.Contains("(no sales here in 90 days)", formatted!.Rationale);
        Assert.Contains("(no sales here in 90 days)", formatted.Instruction);
    }

    [Fact]
    public void Formats_price_reduction_recommendation_without_space_before_percent()
    {
        var insight = Insight(
            recommendation: new Recommendation(ActionType.PriceReduction, RecommendationReason.PriceReduction, TargetPrice: 31_650m, ReductionPercentage: 0.04m));

        var formatted = InsightFormatter.FormatRecommendation(Car(), Dealer, insight);

        Assert.Equal(ActionType.PriceReduction, formatted!.Type);
        Assert.Equal(31_650m, formatted.TargetPrice);
        Assert.Equal("Reduce price by 4% to 31,650 to move the unit before more margin is lost.", formatted.Rationale);
        Assert.Equal("Cut the price 4% to $31,650.", formatted.Instruction);
        Assert.Equal(formatted.Instruction, InsightFormatter.FormatInstruction(insight));
    }
}
