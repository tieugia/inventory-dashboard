namespace Inventory.Application.Dealerships;

internal static class DealershipMapper
{
    public static DealershipResponse ToResponse(Dealership dealership, TimeProvider clock) => new(
        dealership.Id.Value,
        dealership.Name,
        dealership.TimeZone,
        dealership.AgingThresholdDays,
        dealership.FloorplanRate,
        dealership.LocalToday(clock));
}
