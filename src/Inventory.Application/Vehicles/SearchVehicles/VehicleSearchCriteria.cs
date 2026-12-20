using Inventory.Application.Abstractions.Persistence;
using Inventory.Application.Extensions;

namespace Inventory.Application.Vehicles.SearchVehicles;

internal sealed record VehicleSearchCriteria(VehicleFilter? Filter, SortSpec Sort, int Page, int PageSize)
{
    public static VehicleSearchCriteria From(SearchVehiclesQuery query, Dealership dealership, DateOnly today)
    {
        var page = query.Page ?? 1;
        var pageSize = query.PageSize ?? Paging.DefaultPageSize;
        var status = ParseStatus(query.Status);
        AgeBucket? bucket = Aging.TryParseBucket(query.AgeBucket, out var parsedBucket) ? parsedBucket : null;
        SortSpec.TryParse(query.Sort, out var sort);

        var ageRange = ComputeAgeBounds(query, bucket, dealership.AgingThresholdDays);

        if (ageRange.IsEmpty)
            return new VehicleSearchCriteria(null, sort, page, pageSize);

        var filter = new VehicleFilter(
            dealership.Id,
            status,
            query.Make.TrimToNull(),
            query.Model.TrimToNull(),
            StockedOnOrAfter: ageRange.MaxDays is null ? null : today.AddDays(-ageRange.MaxDays.Value),
            StockedOnOrBefore: ageRange.MinDays > 0 ? today.AddDays(-ageRange.MinDays) : null);

        return new VehicleSearchCriteria(filter, sort, page, pageSize);
    }

    private static VehicleStatus? ParseStatus(string? status) => (status ?? "in_stock").ToLowerInvariant() switch
    {
        "sold" => VehicleStatus.Sold,
        "all" => null,
        _ => VehicleStatus.InStock,
    };

    private static AgeRange ComputeAgeBounds(SearchVehiclesQuery query, AgeBucket? ageBucket, int agingThresholdDays)
    {
        var minAgeDays = query.MinAge ?? 0;
        var maxAgeDays = query.MaxAge;

        if (ageBucket is { } selectedBucket)
        {
            var bucketRange = Aging.RangeOf(selectedBucket);
            minAgeDays = Math.Max(minAgeDays, bucketRange.MinDays);
            maxAgeDays = MinNullable(maxAgeDays, bucketRange.MaxDays);
        }

        if (query.Aging == true) minAgeDays = Math.Max(minAgeDays, agingThresholdDays + 1);
        if (query.Aging == false) maxAgeDays = MinNullable(maxAgeDays, agingThresholdDays);

        return new AgeRange(minAgeDays, maxAgeDays);
    }

    private static int? MinNullable(int? first, int? second) =>
        first is null ? second : second is null ? first : Math.Min(first.Value, second.Value);
}
