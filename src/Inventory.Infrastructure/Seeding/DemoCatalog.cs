namespace Inventory.Infrastructure.Seeding;

internal enum StockHealth
{
    BelowTarget,
    SweetSpot,
    OverTarget,
    Excess,
    SlowObsolete,
}

internal sealed record ModelSpec(string Make, string Model, string[] Trims, decimal BaseCost, double Demand);

internal sealed record DealerSpec(string Name, string TimeZone, decimal Rate, int Lines, double Volume);

internal sealed record HealthSpec(
    StockHealth Class,
    double Weight,
    double DemandFactor,
    int MinSupplyDays,
    int MaxSupplyDays,
    double MedianAge);

internal static class DemoCatalog
{
    public static readonly ModelSpec[] Models =
    [
        new("Toyota", "Corolla", ["Ascent", "SX", "ZR"], 22_500m, 9),
        new("Toyota", "Camry", ["Ascent", "SL"], 29_000m, 5),
        new("Toyota", "RAV4", ["GX", "Cruiser", "Edge"], 31_500m, 10),
        new("Toyota", "HiLux", ["Workmate", "SR5", "Rogue"], 38_000m, 8),
        new("Honda", "Civic", ["VTi", "RS"], 23_800m, 6),
        new("Honda", "CR-V", ["Vi", "VTi L"], 32_000m, 6),
        new("Ford", "Ranger", ["XL", "XLT", "Wildtrak"], 36_000m, 10),
        new("Ford", "Everest", ["Ambiente", "Trend", "Platinum"], 43_500m, 4),
        new("Mazda", "CX-5", ["Maxx", "Touring", "Akera"], 28_500m, 7),
        new("Mazda", "Mazda3", ["G20", "G25"], 21_900m, 4),
        new("Hyundai", "Tucson", ["Elite", "Highlander"], 27_400m, 6),
        new("Hyundai", "i30", ["Active", "N Line"], 20_900m, 4),
        new("Kia", "Seltos", ["S", "Sport+", "GT-Line"], 22_800m, 5),
        new("Kia", "Sportage", ["SX", "GT-Line"], 30_500m, 5),
        new("Mitsubishi", "Triton", ["GLX", "GLS"], 33_000m, 5),
        new("Volkswagen", "Golf", ["Life", "R-Line"], 26_600m, 3),
        new("BYD", "Atto 3", ["Standard", "Extended"], 34_000m, 4),
        new("Tesla", "Model Y", ["RWD", "Long Range"], 47_000m, 3),
        new("BMW", "X3", ["xDrive20d", "M40i"], 52_000m, 2),
        new("Mercedes-Benz", "GLC", ["300", "AMG 43"], 58_000m, 2),
    ];

    public static readonly DealerSpec[] Dealers =
    [
        new("Riverside Auto", "Asia/Ho_Chi_Minh", 0.095m, 20, 1.0),
        new("Northside Motors", "Europe/London", 0.072m, 18, 0.9),
        new("Harbour Cars", "Australia/Sydney", 0.081m, 17, 0.85),
        new("Westgate Motor Group", "America/Toronto", 0.068m, 12, 0.55),
        new("Lakeside Prestige", "Europe/Berlin", 0.061m, 8, 0.35),
        new("Hilltop Cars", "Asia/Singapore", 0.058m, 5, 0.2),
    ];

    public static readonly HealthSpec[] HealthMix =
    [
        new(StockHealth.BelowTarget, 0.13, 1.3, 5, 25, 10),
        new(StockHealth.SweetSpot, 0.20, 1.0, 30, 60, 25),
        new(StockHealth.OverTarget, 0.52, 0.8, 60, 130, 42),
        new(StockHealth.Excess, 0.10, 0.45, 150, 320, 170),
        new(StockHealth.SlowObsolete, 0.05, 0.0, 0, 0, 300),
    ];
}
