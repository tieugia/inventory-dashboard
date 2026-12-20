using FluentValidation;

namespace Inventory.Application.Vehicles.SearchVehicles;

public sealed class SearchVehiclesQueryValidator : AbstractValidator<SearchVehiclesQuery>
{
    private static readonly string[] AllowedStatusValues = ["in_stock", "sold", "all"];

    public SearchVehiclesQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .When(x => x.Page is not null)
            .WithMessage("Must be 1 or greater.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, Paging.MaxPageSize)
            .When(x => x.PageSize is not null)
            .WithMessage($"Must be between 1 and {Paging.MaxPageSize}.");

        RuleFor(x => x.MinAge)
            .GreaterThanOrEqualTo(0)
            .When(x => x.MinAge is not null)
            .WithMessage("Must be 0 or greater.");

        RuleFor(x => x.MaxAge)
            .GreaterThanOrEqualTo(0)
            .When(x => x.MaxAge is not null)
            .WithMessage("Must be 0 or greater.");

        RuleFor(x => x.MinAge)
            .LessThanOrEqualTo(x => x.MaxAge)
            .When(x => x.MinAge is not null && x.MaxAge is not null)
            .WithMessage("Must not be greater than maxAge.");

        RuleFor(x => x.AgeBucket)
            .Must(bucket => Aging.TryParseBucket(bucket, out _))
            .When(x => x.AgeBucket is not null)
            .WithMessage("Must be one of 0-30, 31-60, 61-90, 90+.");

        RuleFor(x => x.Status)
            .Must(status => AllowedStatusValues.Contains((status ?? "in_stock").ToLowerInvariant()))
            .WithMessage("Must be one of in_stock, sold, all.");

        RuleFor(x => x.Status)
            .Must((query, status) => !HasAgeFilter(query) || string.Equals(status ?? "in_stock", "in_stock", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Age filters (minAge, maxAge, ageBucket, aging) apply to in-stock vehicles only.");

        RuleFor(x => x.Sort)
            .Must(sort => SortSpec.TryParse(sort, out _))
            .WithMessage(SortSpec.Help);
    }

    private static bool HasAgeFilter(SearchVehiclesQuery query) =>
        query.MinAge is not null
        || query.MaxAge is not null
        || (query.AgeBucket is not null && Aging.TryParseBucket(query.AgeBucket, out _))
        || query.Aging is not null;
}
