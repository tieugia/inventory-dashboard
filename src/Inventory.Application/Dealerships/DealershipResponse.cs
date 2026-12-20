namespace Inventory.Application.Dealerships;

public sealed record DealershipResponse(
    int Id,
    string Name,
    string TimeZone,
    int AgingThresholdDays,
    decimal FloorplanRate,
    DateOnly LocalDate);
