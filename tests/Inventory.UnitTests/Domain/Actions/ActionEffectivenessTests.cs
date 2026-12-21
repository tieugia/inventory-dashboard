namespace Inventory.UnitTests.Domain.Actions;

public class ActionEffectivenessTests
{
    private static readonly DateTimeOffset DoneAt = new(2026, 6, 1, 3, 0, 0, TimeSpan.Zero);

    private static ActionOutcome Outcome(
        ActionType type, ActionStatus status, ActionType? suggested = null,
        VehicleStatus vehicle = VehicleStatus.InStock, DateOnly? soldOn = null) =>
        new(type, status, suggested, DoneAt, vehicle, soldOn);

    [Fact]
    public void Follow_rate_counts_only_actions_that_had_a_suggestion()
    {
        var summary = ActionEffectiveness.Summarize(
        [
            Outcome(ActionType.PriceReduction, ActionStatus.Proposed, suggested: ActionType.PriceReduction),
            Outcome(ActionType.Wholesale, ActionStatus.Done, suggested: ActionType.PriceReduction),
            Outcome(ActionType.Transfer, ActionStatus.Cancelled, suggested: ActionType.Transfer),
            Outcome(ActionType.Other, ActionStatus.Proposed),
        ], "UTC");

        Assert.Equal(new SuggestionAdherence(WithSuggestion: 3, Followed: 2, FollowRate: 0.6667m), summary.Suggestions);
    }

    [Fact]
    public void Days_to_sale_are_averaged_over_done_actions_whose_vehicle_then_sold_at_retail()
    {
        var summary = ActionEffectiveness.Summarize(
        [
            Outcome(ActionType.PriceReduction, ActionStatus.Done, vehicle: VehicleStatus.Sold, soldOn: new DateOnly(2026, 6, 11)),
            Outcome(ActionType.PriceReduction, ActionStatus.Done, vehicle: VehicleStatus.Sold, soldOn: new DateOnly(2026, 6, 6)),
            Outcome(ActionType.PriceReduction, ActionStatus.Done),
            Outcome(ActionType.PriceReduction, ActionStatus.Cancelled, vehicle: VehicleStatus.Sold, soldOn: new DateOnly(2026, 6, 2)),
            Outcome(ActionType.PriceReduction, ActionStatus.Approved),
            Outcome(ActionType.Wholesale, ActionStatus.Done, vehicle: VehicleStatus.Wholesaled, soldOn: new DateOnly(2026, 6, 1)),
        ], "UTC");

        Assert.Equal(
            new ActionTypeEffectiveness(ActionType.PriceReduction, Logged: 5, Open: 1, Done: 3, Cancelled: 1, SoldAfterDone: 2, AverageDaysToSale: 7.5m),
            summary.ByType.Single(row => row.Type == ActionType.PriceReduction));
        Assert.Equal(
            new ActionTypeEffectiveness(ActionType.Wholesale, Logged: 1, Open: 0, Done: 1, Cancelled: 0, SoldAfterDone: 0, AverageDaysToSale: null),
            summary.ByType.Single(row => row.Type == ActionType.Wholesale));
    }

    [Fact]
    public void The_done_date_is_read_in_the_dealership_time_zone()
    {
        // 23:30 UTC on 1 June is already 2 June in Ho Chi Minh City, so a sale on 2 June is the same day.
        var lateDone = new ActionOutcome(
            ActionType.Promotion, ActionStatus.Done, null, new DateTimeOffset(2026, 6, 1, 23, 30, 0, TimeSpan.Zero),
            VehicleStatus.Sold, new DateOnly(2026, 6, 2));

        Assert.Equal(1m, ActionEffectiveness.Summarize([lateDone], "UTC").ByType.Single(row => row.Type == ActionType.Promotion).AverageDaysToSale);
        Assert.Equal(0m, ActionEffectiveness.Summarize([lateDone], "Asia/Ho_Chi_Minh").ByType.Single(row => row.Type == ActionType.Promotion).AverageDaysToSale);
    }

    [Fact]
    public void With_no_actions_every_type_is_listed_with_zeroes_and_no_rate()
    {
        var summary = ActionEffectiveness.Summarize([], "UTC");

        Assert.Null(summary.Suggestions.FollowRate);
        Assert.Equal(Enum.GetValues<ActionType>(), summary.ByType.Select(row => row.Type));
        Assert.All(summary.ByType, row => Assert.Equal(0, row.Logged));
    }
}
