namespace Inventory.Application.Vehicles.GetInventorySummary;

/// <summary>One model's stock at the dealership: how much of it is aging and how fast the model sells here.</summary>
/// <param name="DaysSupply">Days to sell the current stock at the last 90 days' pace; null when none sold.</param>
public sealed record ModelStockResponse(
    string Make,
    string Model,
    int UnitsInStock,
    int AgingUnits,
    decimal AgingDailyHoldingCost,
    decimal? DaysSupply,
    int SoldLast90Days);
