namespace Inventory.Application.Vehicles.SearchVehicles;

internal static class StatusFilter
{
    public const string InStock = "in_stock";
    public const string Sold = "sold";
    public const string Wholesaled = "wholesaled";
    public const string All = "all";

    public static readonly string[] Allowed = [InStock, Sold, Wholesaled, All];

    public static string Normalize(string? status) => (status ?? InStock).ToLowerInvariant();

    public static bool IsAllowed(string? status) => Allowed.Contains(Normalize(status));

    public static VehicleStatus? ToVehicleStatus(string? status) => Normalize(status) switch
    {
        Sold => VehicleStatus.Sold,
        Wholesaled => VehicleStatus.Wholesaled,
        All => null,
        _ => VehicleStatus.InStock,
    };
}
