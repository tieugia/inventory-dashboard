namespace Inventory.Domain.Vehicles;

public static class Aging
{
    public const int DefaultThresholdDays = 90;

    public static DateOnly LocalToday(TimeProvider clock, string timeZoneId)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var localTime = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), timeZone);
        return DateOnly.FromDateTime(localTime.DateTime);
    }

    public static int AgeDays(DateOnly stockedOn, DateOnly today) =>
        Math.Max(0, today.DayNumber - stockedOn.DayNumber);

    public static bool IsAging(int ageDays, int thresholdDays) => ageDays > thresholdDays;

    /// <summary>How far ahead the dashboard warns that a vehicle is about to become aging.</summary>
    public const int ApproachingWindowDays = 14;

    /// <summary>
    /// The ages that become aging within the window: a vehicle at the threshold is aging tomorrow,
    /// one at threshold - window + 1 is aging on the last day of the window.
    /// </summary>
    public static AgeRange ApproachingRange(int thresholdDays, int windowDays = ApproachingWindowDays) =>
        new(Math.Max(0, thresholdDays - windowDays + 1), thresholdDays);

    public static bool IsApproachingAging(int ageDays, int thresholdDays, int windowDays = ApproachingWindowDays)
    {
        var range = ApproachingRange(thresholdDays, windowDays);
        return ageDays >= range.MinDays && ageDays <= range.MaxDays;
    }

    public static AgeBucket BucketOf(int ageDays) => ageDays switch
    {
        <= 30 => AgeBucket.Days0To30,
        <= 60 => AgeBucket.Days31To60,
        <= 90 => AgeBucket.Days61To90,
        _ => AgeBucket.Over90,
    };

    public static string BucketLabel(AgeBucket bucket) => bucket switch
    {
        AgeBucket.Days0To30 => "0-30",
        AgeBucket.Days31To60 => "31-60",
        AgeBucket.Days61To90 => "61-90",
        _ => "90+",
    };

    public static bool TryParseBucket(string? label, out AgeBucket bucket)
    {
        switch (label?.Trim())
        {
            case "0-30":
                bucket = AgeBucket.Days0To30;
                return true;
            case "31-60":
                bucket = AgeBucket.Days31To60;
                return true;
            case "61-90":
                bucket = AgeBucket.Days61To90;
                return true;
            case "90+":
                bucket = AgeBucket.Over90;
                return true;
            default:
                bucket = default;
                return false;
        }
    }

    public static AgeRange RangeOf(AgeBucket bucket) => bucket switch
    {
        AgeBucket.Days0To30 => new AgeRange(0, 30),
        AgeBucket.Days31To60 => new AgeRange(31, 60),
        AgeBucket.Days61To90 => new AgeRange(61, 90),
        _ => new AgeRange(91, null),
    };

    public static decimal HoldingCost(decimal costPrice, decimal annualRate, int ageDays) =>
        Math.Round(costPrice * annualRate / 365m * ageDays, 2, MidpointRounding.AwayFromZero);

    public static decimal DailyInterest(decimal costPrice, decimal annualRate) =>
        Math.Round(costPrice * annualRate / 365m, 2, MidpointRounding.AwayFromZero);

    /// <summary>The price ladder: every <see cref="PriceStepDays"/> days unsold, the price a buyer will pay drops by this share of the list price.</summary>
    public const decimal PriceStepReduction = 0.01m;
    public const int PriceStepDays = 15;

    /// <summary>
    /// What a day of waiting takes off the price the vehicle will sell for. An estimate read from the price ladder,
    /// so the daily cost and the suggested price cut tell the same story. It is not a depreciation model.
    /// </summary>
    public static decimal DailyPriceErosion(decimal listPrice) =>
        Math.Round(listPrice * PriceStepReduction / PriceStepDays, 2, MidpointRounding.AwayFromZero);

    /// <summary>What one more day in stock costs: floorplan interest, which is paid, plus price erosion, which is estimated.</summary>
    public static decimal DailyCost(decimal costPrice, decimal listPrice, decimal annualRate) =>
        DailyInterest(costPrice, annualRate) + DailyPriceErosion(listPrice);

    /// <summary>
    /// What is left of the gross margin once the floorplan interest paid so far is taken off. Negative when it is all gone.
    /// Price erosion is not taken off: the list price has not been cut yet, so it only counts for the days ahead.
    /// </summary>
    public static decimal NetMargin(decimal grossMargin, decimal holdingCost) => grossMargin - holdingCost;

    /// <summary>
    /// Whole days until the daily cost (interest plus price erosion) has used up the net margin:
    /// 0 when it is already gone, null when the vehicle costs nothing to hold.
    /// </summary>
    public static int? DaysUntilMarginGone(decimal netMargin, decimal dailyCost)
    {
        if (dailyCost <= 0) return null;
        return netMargin <= 0 ? 0 : (int)Math.Floor(netMargin / dailyCost);
    }

    /// <summary>
    /// A model is overstocked when the stock on hand takes longer than the target to sell at the recent pace,
    /// or when none sold at all. Ordering more of it only adds to the aging stock.
    /// </summary>
    public static bool IsOverstocked(int unitsInStock, decimal? daysSupply, decimal targetDaysSupply) =>
        unitsInStock > 0 && (daysSupply is null || daysSupply > targetDaysSupply);

    /// <summary>
    /// Days an aging vehicle has been past the threshold with no action open on it: the time lost so far.
    /// Null when it is not aging or someone is already working on it.
    /// </summary>
    public static int? DaysAgingWithoutAction(int ageDays, int thresholdDays, bool hasOpenAction) =>
        IsAging(ageDays, thresholdDays) && !hasOpenAction ? ageDays - thresholdDays : null;

    public static decimal? DaysSupply(int unitsInStock, int unitsSoldInWindow, int windowDays = 90)
    {
        if (unitsSoldInWindow <= 0) return null;
        return Math.Round(unitsInStock / (unitsSoldInWindow / (decimal)windowDays), 1);
    }
}
