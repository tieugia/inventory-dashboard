using System.Globalization;

namespace Inventory.Domain.Vehicles;

public readonly record struct VehicleId(int Value) : IComparable<VehicleId>
{
    public static readonly VehicleId Empty = new(0);

    public int CompareTo(VehicleId other) => Value.CompareTo(other.Value);
    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
