namespace Inventory.Application.Vehicles.GetInventorySummary;

public sealed record AgeBucketSummaryResponse(
    string Bucket,
    int Units,
    decimal StockValueAtCost,
    decimal HoldingCost);
