using Inventory.Application.Abstractions.Persistence;

namespace Inventory.Application.Vehicles.SearchVehicles;

internal enum ComputedSort
{
    HoldingCost,
    Priority,
}

internal readonly record struct SortSpec(StoredSort? Stored, ComputedSort? Computed, bool Descending)
{
    public const string Help = "Use one of age, stockedOn, listPrice, costPrice, year, make, holdingCost, priority; prefix with '-' for descending.";

    public static bool TryParse(string? sortExpression, out SortSpec spec)
    {
        var normalized = string.IsNullOrWhiteSpace(sortExpression) ? "-age" : sortExpression.Trim();
        var isDescending = normalized.StartsWith('-');
        var fieldName = normalized.TrimStart('-', '+').ToLowerInvariant();

        spec = fieldName switch
        {
            "age" => new(new StoredSort(StoredSortField.StockedOn, !isDescending), null, isDescending),
            "stockedon" => new(new StoredSort(StoredSortField.StockedOn, isDescending), null, isDescending),
            "listprice" => new(new StoredSort(StoredSortField.ListPrice, isDescending), null, isDescending),
            "costprice" => new(new StoredSort(StoredSortField.CostPrice, isDescending), null, isDescending),
            "year" => new(new StoredSort(StoredSortField.Year, isDescending), null, isDescending),
            "make" => new(new StoredSort(StoredSortField.Make, isDescending), null, isDescending),
            "holdingcost" => new(null, ComputedSort.HoldingCost, isDescending),
            "priority" => new(null, ComputedSort.Priority, isDescending),
            _ => default,
        };
        return spec.Stored is not null || spec.Computed is not null;
    }
}
