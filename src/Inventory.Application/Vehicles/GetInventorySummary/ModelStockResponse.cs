namespace Inventory.Application.Vehicles.GetInventorySummary;

/// <summary>One model's stock at the dealership: how much of it is aging and how fast the model sells here.</summary>
/// <param name="HoldOrdering">True when the model is overstocked here: over the days-of-supply target, or no sales in 90 days.</param>
/// <param name="DaysSupply">Days to sell the current stock at the last 90 days' pace; null when none sold.</param>
public sealed record ModelStockResponse(
    string Make,
    string Model,
    int UnitsInStock,
    int AgingUnits,
    decimal AgingDailyCost,
    decimal? DaysSupply,
    int SoldLast90Days,
    bool HoldOrdering);
