using System.Globalization;

namespace Inventory.Domain.Actions;

public readonly record struct ActionEventId(long Value) : IComparable<ActionEventId>
{
    public static readonly ActionEventId Empty = new(0);

    public int CompareTo(ActionEventId other) => Value.CompareTo(other.Value);
    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
