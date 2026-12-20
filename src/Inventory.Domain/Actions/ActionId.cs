using System.Globalization;

namespace Inventory.Domain.Actions;

public readonly record struct ActionId(long Value) : IComparable<ActionId>
{
    public static readonly ActionId Empty = new(0);

    public int CompareTo(ActionId other) => Value.CompareTo(other.Value);
    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
