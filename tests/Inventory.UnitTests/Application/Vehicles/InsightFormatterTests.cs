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
        false,
        holdingCost,
        Aging.DailyCost(30_000m, 33_000m, Dealer.FloorplanRate, InventoryPolicy.Default), // 8.22 of interest + 22.00 of price erosion
        Aging.DailyInterest(30_000m, Dealer.FloorplanRate),
        3_000m - holdingCost,
        Aging.DaysUntilMarginGone(3_000m - holdingCost, Aging.DailyCost(30_000m, 33_000m, Dealer.FloorplanRate, InventoryPolicy.Default)),
        Aging.DaysAgingWithoutAction(ageDays, Dealer.AgingThresholdDays, hasOpenAction: false),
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
        Assert.Equal(
            "Stops $30.22/day of interest and price erosion and frees $30,000 of floorplan credit. The wholesale price is not modelled: compare the auction offer with the cost price of $30,000.",
            formatted.ExpectedImpact);
        Assert.StartsWith("Wholesale now to stop $", formatted.Instruction);
        Assert.EndsWith("/day of cost after 180 days in stock.", formatted.Instruction);
    }

    [Fact]
    public void Formats_retail_no_longer_pays_recommendation_with_the_forward_looking_numbers()
    {
        // 600 of margin is left and a day costs 30.22: 19 days.
        var insight = Insight(
            holdingCost: 2_400m,
            recommendation: new Recommendation(
                ActionType.Wholesale,
                RecommendationReason.RetailNoLongerPays,
                ReductionPercentage: 0.07m,
                RetailPriceAfterCut: 30_200m));

        var formatted = InsightFormatter.FormatRecommendation(Car(list: 32_500m), Dealer, insight);

        Assert.Equal(ActionType.Wholesale, formatted!.Type);
        Assert.Null(formatted.TargetPrice);
        Assert.Equal(
            "Selling retail would take a 7% price cut to 30,200, leaving 200 over cost. At 30.22 a day of interest and price erosion, the 600 of margin still left is gone in 19 days. Retail no longer pays from here, so wholesale to stop the cost.",
            formatted.Rationale);
        Assert.Equal(
            "Wholesale now: $600 of margin is left and waiting costs $30.22/day, so retail no longer pays.",
            formatted.Instruction);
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
        Assert.Equal(
            "Days of supply for this unit: 150 here, 30 at Northside Motors after it arrives. Until it sells it still costs $30.22/day. Transfer cost and time in transit are not modelled.",
            formatted.ExpectedImpact);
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
        // List 33,000 -> 31,650 gives up 1,350 and leaves 1,650 over the 30,000 cost; 30.22 a day is 907 in 30 days.
        Assert.Equal(
            "Gives up $1,350 of margin and leaves $1,650 at the new price. Selling stops $30.22/day of interest and price erosion: about $907 more if it takes 30 days.",
            formatted.ExpectedImpact);
    }
}
