
namespace Inventory.UnitTests.Domain.Vehicles;

public class AgingTests
{
    [Theory]
    [InlineData(89, false)]
    [InlineData(90, false)] // "more than 90 days": day 90 is not aging yet
    [InlineData(91, true)]
    [InlineData(250, true)]
    public void Aging_is_strictly_greater_than_threshold(int age, bool expected) =>
        Assert.Equal(expected, Aging.IsAging(age, 90));

    [Fact]
    public void Threshold_is_configurable() => Assert.True(Aging.IsAging(76, 75));

    [Fact]
    public void Age_is_whole_days_between_stocking_date_and_today()
    {
        var today = new DateOnly(2026, 12, 18);
        Assert.Equal(0, Aging.AgeDays(today, today));
        Assert.Equal(1, Aging.AgeDays(today.AddDays(-1), today));
        Assert.Equal(91, Aging.AgeDays(new DateOnly(2026, 9, 18), today));
    }

    [Fact]
    public void Age_is_never_negative_for_a_future_stocking_date() =>
        Assert.Equal(0, Aging.AgeDays(new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 18)));

    [Theory]
    [InlineData(0, AgeBucket.Days0To30)]
    [InlineData(30, AgeBucket.Days0To30)]
    [InlineData(31, AgeBucket.Days31To60)]
    [InlineData(60, AgeBucket.Days31To60)]
    [InlineData(61, AgeBucket.Days61To90)]
    [InlineData(90, AgeBucket.Days61To90)]
    [InlineData(91, AgeBucket.Over90)]
    public void Buckets_have_inclusive_edges(int age, AgeBucket expected) =>
        Assert.Equal(expected, Aging.BucketOf(age));

    [Fact]
    public void Every_bucket_range_maps_back_to_the_same_bucket()
    {
        foreach (var b in Enum.GetValues<AgeBucket>())
        {
            var (min, max) = Aging.RangeOf(b);
            Assert.Equal(b, Aging.BucketOf(min));
            Assert.Equal(b, Aging.BucketOf(max ?? 10_000));
        }
    }

    [Fact]
    public void Local_today_follows_the_dealership_time_zone_across_midnight()
    {
        // 17:30 UTC on 17 Dec is already 00:30 on 18 Dec in Ho Chi Minh City (UTC+7) but still 17 Dec in London.
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 17, 17, 30, 0, TimeSpan.Zero));
        var stocked = new DateOnly(2026, 12, 17);

        var hanoiToday = Aging.LocalToday(clock, "Asia/Ho_Chi_Minh");
        var londonToday = Aging.LocalToday(clock, "Europe/London");

        Assert.Equal(new DateOnly(2026, 12, 18), hanoiToday);
        Assert.Equal(new DateOnly(2026, 12, 17), londonToday);
        Assert.Equal(1, Aging.AgeDays(stocked, hanoiToday));
        Assert.Equal(0, Aging.AgeDays(stocked, londonToday));
    }

    [Fact]
    public void Holding_cost_is_cost_times_annual_rate_over_365_times_days()
    {
        Assert.Equal(100.00m, Aging.HoldingCost(36_500m, 0.10m, 10));
        Assert.Equal(0m, Aging.HoldingCost(36_500m, 0.10m, 0));
        // 25,880 x 9.5% / 365 x 208 = 1,401.07 (rounded to cents)
        Assert.Equal(1401.07m, Aging.HoldingCost(25_880m, 0.095m, 208));
    }

    [Fact]
    public void Daily_holding_cost_is_one_day_of_interest() =>
        Assert.Equal(10.00m, Aging.DailyInterest(36_500m, 0.10m));

    [Fact]
    public void Daily_cost_is_interest_plus_the_price_erosion_read_from_the_price_ladder()
    {
        // Mazda CX-5 Maxx in the demo: cost 26,890 at 9.5%, list 30,590 losing 1% every 15 days.
        Assert.Equal(7.00m, Aging.DailyInterest(26_890m, 0.095m));
        Assert.Equal(20.39m, Aging.DailyPriceErosion(30_590m, InventoryPolicy.Default));
        Assert.Equal(27.39m, Aging.DailyCost(26_890m, 30_590m, 0.095m, InventoryPolicy.Default));
        // 3,700 gross less 1,099 of interest paid leaves 2,601: 94 days at 27.39, not the 371 that interest alone suggests.
        Assert.Equal(94, Aging.DaysUntilMarginGone(Aging.NetMargin(3_700m, 1_099m), 27.39m));
        Assert.Equal(371, Aging.DaysUntilMarginGone(Aging.NetMargin(3_700m, 1_099m), 7.00m));
    }

    [Theory]
    [InlineData(4, 120.0, true)]   // over the 90-day target
    [InlineData(4, 90.0, false)]   // at the target is still fine
    [InlineData(4, 51.0, false)]
    [InlineData(4, null, true)]    // none sold in the window
    [InlineData(0, null, false)]   // nothing in stock, nothing to hold back
    public void A_model_is_overstocked_above_the_days_of_supply_target_or_with_no_sales(int unitsInStock, double? daysSupply, bool expected) =>
        Assert.Equal(expected, Aging.IsOverstocked(unitsInStock, (decimal?)daysSupply, 90m));

    [Fact]
    public void Days_aging_without_action_count_from_the_threshold_and_stop_when_someone_acts()
    {
        Assert.Equal(10, Aging.DaysAgingWithoutAction(ageDays: 100, thresholdDays: 90, hasOpenAction: false));
        Assert.Null(Aging.DaysAgingWithoutAction(100, 90, hasOpenAction: true));
        Assert.Null(Aging.DaysAgingWithoutAction(90, 90, hasOpenAction: false)); // not aging yet
    }

    [Fact]
    public void Days_supply_is_stock_over_daily_sales_rate()
    {
        Assert.Equal(30m, Aging.DaysSupply(unitsInStock: 10, unitsSoldInWindow: 30, windowDays: 90));
        Assert.Equal(270m, Aging.DaysSupply(3, 1, 90));
        Assert.Null(Aging.DaysSupply(5, 0, 90)); // nothing sold: unlimited supply
    }

    [Theory]
    [InlineData(839, 6.68, 125)]  // 839 / 6.68 = 125.6 -> 125 whole days left
    [InlineData(6.68, 6.68, 1)]
    [InlineData(6.67, 6.68, 0)]   // less than one day of cost left
    [InlineData(0, 6.68, 0)]
    [InlineData(-500, 6.68, 0)]   // already gone
    public void Days_until_the_margin_is_gone_counts_whole_days_of_holding_cost_the_net_margin_still_covers(
        double netMargin, double dailyCost, int expectedDays) =>
        Assert.Equal(expectedDays, Aging.DaysUntilMarginGone((decimal)netMargin, (decimal)dailyCost));

    [Fact]
    public void A_vehicle_that_costs_nothing_to_hold_has_no_margin_deadline() =>
        Assert.Null(Aging.DaysUntilMarginGone(1_000m, 0m));

    [Fact]
    public void Net_margin_is_the_gross_margin_less_the_holding_cost_paid_so_far() =>
        Assert.Equal(839m, Aging.NetMargin(grossMargin: 2_610m, holdingCost: 1_771m));

    [Theory]
    [InlineData(76, false)] // aging in 15 days: outside the window
    [InlineData(77, true)]  // aging on the 14th day
    [InlineData(90, true)]  // aging tomorrow
    [InlineData(91, false)] // already aging
    public void A_vehicle_is_approaching_aging_when_it_crosses_the_threshold_within_14_days(int ageDays, bool expected) =>
        Assert.Equal(expected, Aging.IsApproachingAging(ageDays, thresholdDays: 90));

    [Fact]
    public void The_approaching_window_follows_the_dealership_threshold()
    {
        Assert.Equal(new AgeRange(47, 60), Aging.ApproachingRange(thresholdDays: 60));
        Assert.True(Aging.IsApproachingAging(50, thresholdDays: 60));
        Assert.False(Aging.IsApproachingAging(80, thresholdDays: 60)); // already aging at a 60-day dealership
        Assert.Equal(new AgeRange(0, 10), Aging.ApproachingRange(thresholdDays: 10));
    }
}
