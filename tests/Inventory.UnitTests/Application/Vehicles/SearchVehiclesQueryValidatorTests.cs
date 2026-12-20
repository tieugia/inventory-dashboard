using Inventory.Application.Vehicles.SearchVehicles;

namespace Inventory.UnitTests.Application.Vehicles;

public class SearchVehiclesQueryValidatorTests
{
    private readonly SearchVehiclesQueryValidator _validator = new();

    [Fact]
    public void Default_query_is_valid()
    {
        var result = _validator.Validate(new SearchVehiclesQuery(DealershipId: 1));
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Rejects_out_of_range_paging_and_inverted_age_bounds()
    {
        var result = _validator.Validate(new SearchVehiclesQuery(
            DealershipId: 1, MinAge: 60, MaxAge: 30, Page: 0, PageSize: Paging.MaxPageSize + 1));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(SearchVehiclesQuery.Page));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(SearchVehiclesQuery.PageSize));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(SearchVehiclesQuery.MinAge));
    }

    [Fact]
    public void Rejects_age_filters_when_status_is_not_in_stock()
    {
        var result = _validator.Validate(new SearchVehiclesQuery(
            DealershipId: 1, Status: "sold", Aging: true));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(SearchVehiclesQuery.Status));
    }

    [Fact]
    public void Rejects_unknown_bucket_and_sort_expression()
    {
        var result = _validator.Validate(new SearchVehiclesQuery(
            DealershipId: 1, AgeBucket: "100-200", Sort: "colour"));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(SearchVehiclesQuery.AgeBucket));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(SearchVehiclesQuery.Sort));
    }
}
