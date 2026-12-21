using Inventory.Domain.Prioritization;
using Inventory.Domain.Vehicles;
using Inventory.SharedKernel;

namespace Inventory.Domain.Dealerships;

public sealed class Dealership : Entity
{
    private Dealership() { }

    public DealershipId Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string TimeZone { get; private set; } = string.Empty;
    public int AgingThresholdDays { get; private set; } = Aging.DefaultThresholdDays;
    public decimal FloorplanRate { get; private set; }

    public static Dealership Create(
        string name,
        string timeZone,
        int agingThresholdDays,
        decimal floorplanRate,
        DealershipId id = default) => new()
    {
        Id = id,
        Name = name,
        TimeZone = timeZone,
        AgingThresholdDays = agingThresholdDays,
        FloorplanRate = floorplanRate,
    };

    /// <summary>The rule numbers this dealership runs on. Every dealership uses the default set until one is stored for it.</summary>
    public InventoryPolicy Policy => InventoryPolicy.Default;

    public DateOnly LocalToday(TimeProvider clock) => Aging.LocalToday(clock, TimeZone);

    public bool IsVehicleAging(int ageDays) => Aging.IsAging(ageDays, AgingThresholdDays);
}
