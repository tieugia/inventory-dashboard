namespace Inventory.Application.Vehicles.GetInventorySummary;

/// <summary>In-stock vehicles that are not aging yet but will be within <see cref="WindowDays"/> days.</summary>
/// <param name="MinAgeDays">Youngest age that crosses the threshold inside the window; use with MaxAgeDays to list them.</param>
/// <param name="DailyHoldingCost">Daily holding cost that joins the aging total if none of them sells first.</param>
public sealed record ApproachingAgingResponse(
    int WindowDays,
    int Units,
    int MinAgeDays,
    int MaxAgeDays,
    decimal DailyHoldingCost);
