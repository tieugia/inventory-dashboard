namespace Inventory.Application.Vehicles;

public sealed record VehicleSummaryResponse(
    int Id,
    string Vin,
    int DealershipId,
    string Make,
    string Model,
    int Year,
    string? Trim,
    VehicleStatus Status,
    DateOnly StockedOn,
    DateOnly? SoldOn,
    int AgeDays,
    string AgeBucket,
    bool IsAging,
    decimal CostPrice,
    decimal ListPrice,
    decimal HoldingCost,
    int PriorityScore,
    string? RecommendedAction,
    OpenActionResponse? OpenAction);
