using System.Globalization;

namespace Inventory.Domain.Dealerships;

public readonly record struct DealershipId(int Value) : IComparable<DealershipId>
{
    public static readonly DealershipId Empty = new(0);

    public int CompareTo(DealershipId other) => Value.CompareTo(other.Value);
    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
