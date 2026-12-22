
namespace Inventory.UnitTests.Domain.Prioritization;

public class PriorityScorerTests
{
    private static VehicleFacts Facts(
        int age = 120, int threshold = 90, decimal cost = 30_000m, decimal list = 33_000m,
        decimal? holding = null, decimal? supply = 60m, ActionStatus? open = null) =>
        new(age, threshold, cost, list,
            holding ?? Aging.HoldingCost(cost, 0.10m, age), Aging.DailyCost(cost, list, 0.10m, InventoryPolicy.Default), supply, open);

    [Fact]
    public void Score_is_the_sum_of_the_reasons_and_reasons_are_sorted_by_weight()
    {
        var r = Default.Score(Facts());

        Assert.Equal(r.Reasons.Sum(x => x.Points), r.Score);
        Assert.Equal(r.Reasons.OrderByDescending(x => x.Points).Select(x => x.Kind), r.Reasons.Select(x => x.Kind));
    }

    [Fact]
    public void Age_points_grow_past_the_threshold_and_cap_at_twice_the_threshold()
    {
        int AgePoints(int age) => Default.Score(Facts(age: age)).Reasons.FirstOrDefault(x => x.Kind == PriorityReasonKind.Age)?.Points ?? 0;

        Assert.True(AgePoints(91) < AgePoints(150));
        Assert.Equal(InventoryPolicy.Default.AgeWeight, AgePoints(180));
        Assert.Equal(InventoryPolicy.Default.AgeWeight, AgePoints(400));
    }

    [Theory]
    [InlineData(32)]
    [InlineData(46)]
    [InlineData(90)] // the threshold day itself is not aging
    public void Stock_that_is_not_aging_scores_zero_even_with_a_slow_model_and_no_action(int age)
    {
        var notAging = Default.Score(Facts(age: age, supply: null, open: null));

        Assert.Equal(0, notAging.Score);
        Assert.Empty(notAging.Reasons);
    }

    [Fact]
    public void Every_aging_vehicle_outranks_every_vehicle_that_is_not_aging()
    {
        // The weakest aging case: one day over, fast model, action already open.
        var barelyAging = Default.Score(Facts(age: 91, supply: 10m, open: ActionStatus.Approved));
        // The strongest case that is not aging: threshold day, list below cost, no sales, no action.
        var notAging = Default.Score(Facts(age: 90, list: 29_000m, supply: null, open: null));

        Assert.True(barelyAging.Score > notAging.Score);
    }

    [Fact]
    public void Margin_points_measure_how_much_of_the_margin_interest_has_eaten()
    {
        // margin 3,000; holding 1,500 = 50% -> 15 of 30 points
        var r = Default.Score(Facts(holding: 1_500m));
        var margin = Assert.Single(r.Reasons, x => x.Kind == PriorityReasonKind.Margin);
        Assert.Equal(15, margin.Points);
    }

    [Fact]
    public void Selling_at_or_below_cost_takes_the_full_margin_weight()
    {
        var r = Default.Score(Facts(cost: 30_000m, list: 29_500m));
        Assert.Equal(InventoryPolicy.Default.MarginWeight, r.Reasons.Single(x => x.Kind == PriorityReasonKind.Margin).Points);
    }

    [Fact]
    public void A_model_with_no_recent_sales_takes_the_full_supply_weight()
    {
        var r = Default.Score(Facts(supply: null));
        var reason = r.Reasons.Single(x => x.Kind == PriorityReasonKind.SlowModel);
        Assert.Equal(InventoryPolicy.Default.SupplyWeight, reason.Points);
    }

    [Fact]
    public void An_open_action_removes_the_no_action_points()
    {
        var without = Default.Score(Facts());
        var with = Default.Score(Facts(open: ActionStatus.Approved));

        Assert.Contains(without.Reasons, x => x.Kind == PriorityReasonKind.NoAction);
        Assert.DoesNotContain(with.Reasons, x => x.Kind == PriorityReasonKind.NoAction);
        Assert.Equal(without.Score - InventoryPolicy.Default.NoActionWeight, with.Score);
    }

    [Fact]
    public void Older_slower_unactioned_car_outranks_a_fresher_one()
    {
        var urgent = Default.Score(Facts(age: 200, supply: null));
        var calm = Default.Score(Facts(age: 95, supply: 20m, open: ActionStatus.Proposed));
        Assert.True(urgent.Score > calm.Score);
        Assert.InRange(urgent.Score, 0, 100);
    }
}

public class ActionRecommenderTests
{
    private static VehicleFacts Facts(
        int age = 110, int threshold = 90, decimal cost = 30_000m, decimal list = 33_000m,
        decimal holding = 800m, decimal? supply = 45m, decimal daily = 10m) =>
        new(age, threshold, cost, list, holding, daily, supply, null);

    private static readonly TransferCandidate FastStore = new(2, 20m);

    [Fact]
    public void No_recommendation_for_stock_that_is_not_aging() =>
        Assert.Null(Default.Recommend(Facts(age: 90), FastStore));

    [Fact]
    public void The_default_policy_numbers_change_only_with_its_version()
    {
        // Actions store the policy version they were suggested under. If a number here changes and the version
        // does not, old actions would claim rules they were never made with: change both, then this test.
        Assert.Equal(
            new InventoryPolicy(
                Version: "2026-12.1",
                SlowDaysSupply: 90m, BaseReduction: 0.03m, StepReduction: 0.01m, StepDays: 15, MaxReduction: 0.10m,
                RetailHorizonDays: 30,
                AgeWeight: 40, MarginWeight: 30, SupplyWeight: 20, NoActionWeight: 10, SupplyCeilingDays: 180m),
            InventoryPolicy.Default);
        Assert.Equal(100, InventoryPolicy.Default.AgeWeight + InventoryPolicy.Default.MarginWeight
                          + InventoryPolicy.Default.SupplyWeight + InventoryPolicy.Default.NoActionWeight);
    }

    [Fact]
    public void A_different_policy_changes_the_suggestion()
    {
        var deeperCuts = InventoryPolicy.Default with { Version = "test", BaseReduction = 0.06m };
        var patient = InventoryPolicy.Default with { Version = "test", SlowDaysSupply = 500m };
        var slowHere = Facts(supply: 200m);

        Assert.Equal(0.03m, Default.SuggestedReduction(95, 90));
        Assert.Equal(0.06m, Default.SuggestedReduction(95, 90, deeperCuts));
        Assert.Equal(ActionType.Transfer, Default.Recommend(slowHere, FastStore)!.Type);
        Assert.Equal(ActionType.PriceReduction, Default.Recommend(slowHere, FastStore, patient)!.Type);
    }

    [Fact]
    public void Wholesale_at_twice_the_threshold()
    {
        var r = Default.Recommend(Facts(age: 180), FastStore);
        Assert.Equal(ActionType.Wholesale, r!.Type);
        Assert.Equal(RecommendationReason.PastDoubleThreshold, r.Reason);
    }

    [Theory]
    // Gross margin 3,000 and a daily cost of 10: interest already paid decides how many days are left.
    [InlineData(2_710, ActionType.Wholesale)]      // 290 left: 29 days
    [InlineData(2_700, ActionType.Wholesale)]      // 300 left: 30 days, one more month earns nothing
    [InlineData(2_690, ActionType.PriceReduction)] // 310 left: 31 days
    public void Wholesale_when_the_margin_left_is_gone_within_30_days_at_the_daily_cost(int interestPaid, ActionType expected)
    {
        var r = Default.Recommend(Facts(holding: interestPaid), null);

        Assert.Equal(expected, r!.Type);
        if (expected == ActionType.Wholesale)
        {
            Assert.Equal(RecommendationReason.RetailNoLongerPays, r.Reason);
            Assert.Null(r.TargetPrice); // a wholesale has no retail target price
            Assert.NotNull(r.RetailPriceAfterCut);
        }
    }

    [Fact]
    public void The_daily_cost_counts_price_erosion_so_the_rule_can_fire_long_before_interest_alone_would()
    {
        // 2,000 of margin left. On interest alone (8.22 a day) that lasts 243 days; with price erosion (30.22 a day) it is 66.
        var interestOnly = Facts(holding: 1_000m, daily: Aging.DailyInterest(30_000m, 0.10m));
        var withErosion = Facts(holding: 1_000m, daily: Aging.DailyCost(30_000m, 33_000m, 0.10m, InventoryPolicy.Default));
        Assert.Equal(243, Aging.DaysUntilMarginGone(interestOnly.NetMargin, interestOnly.DailyCost));
        Assert.Equal(66, Aging.DaysUntilMarginGone(withErosion.NetMargin, withErosion.DailyCost));

        // 800 left: 97 days on interest alone, 26 with erosion. Only the full daily cost says wholesale.
        Assert.Equal(ActionType.PriceReduction, Default.Recommend(interestOnly with { HoldingCost = 2_200m }, null)!.Type);
        Assert.Equal(ActionType.Wholesale, Default.Recommend(withErosion with { HoldingCost = 2_200m }, null)!.Type);
    }

    [Fact]
    public void A_transfer_is_preferred_while_the_margin_left_lasts_longer_than_30_days()
    {
        // 1,240 of margin less 800 of interest paid leaves 440: 44 days at 10 a day, so the car is worth moving.
        var r = Default.Recommend(Facts(age: 100, list: 31_240m, supply: null), FastStore);
        Assert.Equal(ActionType.Transfer, r!.Type);
    }

    [Fact]
    public void Wholesale_beats_a_transfer_when_no_margin_is_left()
    {
        var r = Default.Recommend(Facts(age: 100, list: 30_250m, supply: null), FastStore);
        Assert.Equal(ActionType.Wholesale, r!.Type);
        Assert.Equal(RecommendationReason.RetailNoLongerPays, r.Reason);
    }

    [Fact]
    public void Transfer_when_slow_here_and_another_dealership_sells_twice_as_fast()
    {
        var r = Default.Recommend(Facts(supply: 150m), FastStore);

        Assert.Equal(ActionType.Transfer, r!.Type);
        Assert.Equal(RecommendationReason.FasterElsewhere, r.Reason);
        Assert.Equal(2, r.TargetDealershipId);
    }

    [Fact]
    public void Transfer_when_the_model_has_not_sold_here_at_all()
    {
        var r = Default.Recommend(Facts(supply: null), FastStore);
        Assert.Equal(ActionType.Transfer, r!.Type);
        Assert.Equal(RecommendationReason.FasterElsewhere, r.Reason);
    }

    [Fact]
    public void Price_reduction_when_no_other_dealership_is_clearly_faster()
    {
        var notMuchFaster = FastStore with { DaysSupplyAfterTransfer = 80m };
        Assert.Equal(ActionType.PriceReduction, Default.Recommend(Facts(supply: 150m), notMuchFaster)!.Type);
        Assert.Equal(ActionType.PriceReduction, Default.Recommend(Facts(supply: 150m), null)!.Type);
    }

    [Theory]
    [InlineData(89.9, ActionType.Transfer)]
    [InlineData(90.0, ActionType.PriceReduction)] // at the slow line the receiver has no room left
    [InlineData(120.0, ActionType.PriceReduction)]
    public void Transfer_only_while_the_receiving_dealership_stays_below_the_slow_line(double supplyAfterTransfer, ActionType expected)
    {
        var receiver = new TransferCandidate(2, (decimal)supplyAfterTransfer);
        Assert.Equal(expected, Default.Recommend(Facts(supply: null), receiver)!.Type);
    }

    [Fact]
    public void Price_reduction_when_the_model_sells_fine_here()
    {
        var r = Default.Recommend(Facts(supply: 45m), FastStore);
        Assert.Equal(ActionType.PriceReduction, r!.Type);
        Assert.Equal(RecommendationReason.PriceReduction, r.Reason);
        Assert.Equal(0.04m, r.ReductionPercentage);
        Assert.NotNull(r.TargetPrice);
    }

    [Theory]
    [InlineData(91, 3)]
    [InlineData(104, 3)]
    [InlineData(105, 4)]  // one full 15-day step past 90
    [InlineData(150, 7)]
    [InlineData(400, 10)] // capped
    public void Suggested_reduction_steps_up_every_15_days_and_caps_at_10_percent(int age, int expectedPercent) =>
        Assert.Equal(expectedPercent / 100m, Default.SuggestedReduction(age, 90));

    [Fact]
    public void Target_price_is_rounded_down_and_never_below_cost()
    {
        var r = Default.Recommend(Facts(age: 100, cost: 30_000m, list: 33_333m, holding: 500m), null);
        Assert.Equal(32_300m, r!.TargetPrice); // 33,333 x 0.97 = 32,333 -> 32,300

        var thin = Default.Recommend(Facts(age: 170, cost: 30_000m, list: 31_000m, holding: 900m), null);
        Assert.Equal(30_000m, thin!.RetailPriceAfterCut); // 8% off (28,520) would be below cost
        Assert.Equal(ActionType.Wholesale, thin.Type);    // and selling at cost earns nothing
    }
}

/// <summary>The rules with the default policy, for the tests that are about a rule rather than about a policy.</summary>
file static class Default
{
    public static PriorityResult Score(VehicleFacts facts, InventoryPolicy? policy = null) =>
        PriorityScorer.Score(facts, policy ?? InventoryPolicy.Default);

    public static Recommendation? Recommend(VehicleFacts facts, TransferCandidate? elsewhere, InventoryPolicy? policy = null) =>
        ActionRecommender.Recommend(facts, elsewhere, policy ?? InventoryPolicy.Default);

    public static decimal SuggestedReduction(int ageDays, int thresholdDays, InventoryPolicy? policy = null) =>
        ActionRecommender.SuggestedReduction(ageDays, thresholdDays, policy ?? InventoryPolicy.Default);
}
