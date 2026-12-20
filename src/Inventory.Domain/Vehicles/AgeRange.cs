namespace Inventory.Domain.Vehicles;

public sealed record AgeRange(int MinDays, int? MaxDays)
{
    public bool IsEmpty => MaxDays is not null && MinDays > MaxDays;
}
