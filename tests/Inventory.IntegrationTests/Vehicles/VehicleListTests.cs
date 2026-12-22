using System.Net;
using Inventory.Application.Vehicles.GetInventorySummary;
using Inventory.Application.Vehicles;
using Inventory.IntegrationTests.Fixtures;

namespace Inventory.IntegrationTests.Vehicles;

public class VehicleListTests : IntegrationTestBase
{
    private async Task<PagedResult<VehicleSummaryResponse>> ListVehiclesAsync(string query = "")
    {
        var response = await App.Client().GetAsync($"/api/v1/dealerships/{Data.DealerId}/vehicles{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadAsync<PagedResult<VehicleSummaryResponse>>();
    }

    private static int[] SortedIds(PagedResult<VehicleSummaryResponse> page) =>
        page.Items.Select(vehicle => vehicle.Id).Order().ToArray();

    private static int[] ExpectedSet(params int[] ids) => ids.Order().ToArray();

    [Fact]
    public async Task Default_lists_stock_only_oldest_first_with_computed_age_and_cost()
    {
        var page = await ListVehiclesAsync();

        Assert.Equal(7, page.TotalItems); // the sold car is excluded
        Assert.Equal([200, 120, 91, 90, 31, 30, 0], page.Items.Select(vehicle => vehicle.AgeDays));

        var oldest = page.Items[0];
        Assert.Equal("90+", oldest.AgeBucket);
        Assert.True(oldest.IsAging);
        Assert.Equal(Aging.HoldingCost(50_000m, TestData.Rate, 200), oldest.HoldingCost);

        // Forward-looking: 5,000 gross - 2,739.73 of interest paid = 2,260.27 left.
        // A day costs 13.70 of interest + 36.67 of price erosion (55,000 x 1% / 15) = 50.37 -> 44 days.
        Assert.Equal(13.70m, oldest.DailyInterest);
        Assert.Equal(50.37m, oldest.DailyCost);
        Assert.Equal(5_000m - oldest.HoldingCost, oldest.NetMargin);
        Assert.Equal(44, oldest.DaysUntilMarginGone);
        Assert.Equal(110, oldest.DaysAgingWithoutAction);
        Assert.Null(page.Items[^1].DaysAgingWithoutAction); // a fresh car is not waiting for anyone
        Assert.Equal(TestApp.Today.Year > 2025, oldest.IsPriorModelYear); // seeded as model year 2025
    }

    [Fact]
    public async Task Aging_filter_excludes_day_90_and_includes_day_91()
    {
        var agingPage = await ListVehiclesAsync("?aging=true");
        Assert.Equal(ExpectedSet(Data.Age91, Data.Age120, Data.Age200), SortedIds(agingPage));
        Assert.All(agingPage.Items, vehicle => Assert.True(vehicle.IsAging));

        var notAgingPage = await ListVehiclesAsync("?aging=false");
        Assert.Equal(ExpectedSet(Data.Age0, Data.Age30, Data.Age31, Data.Age90), SortedIds(notAgingPage));
    }

    [Theory]
    [InlineData("0-30")]
    [InlineData("31-60")]
    [InlineData("61-90")]
    [InlineData("90%2B")] // "90+" URL-encoded
    public async Task Age_bucket_filter_matches_bucket_edges(string bucket)
    {
        var page = await ListVehiclesAsync($"?ageBucket={bucket}");
        var expected = Uri.UnescapeDataString(bucket) switch
        {
            "0-30" => ExpectedSet(Data.Age0, Data.Age30),
            "31-60" => ExpectedSet(Data.Age31),
            "61-90" => ExpectedSet(Data.Age90),
            _ => ExpectedSet(Data.Age91, Data.Age120, Data.Age200),
        };
        Assert.Equal(expected, SortedIds(page));
    }

    [Fact]
    public async Task Min_and_max_age_are_inclusive()
    {
        var page = await ListVehiclesAsync("?minAge=30&maxAge=91");
        Assert.Equal(ExpectedSet(Data.Age30, Data.Age31, Data.Age90, Data.Age91), SortedIds(page));
    }

    [Fact]
    public async Task Make_and_model_filters_ignore_case()
    {
        Assert.Equal(ExpectedSet(Data.Age0, Data.Age30, Data.Age91), SortedIds(await ListVehiclesAsync("?make=ford")));
        Assert.Equal(ExpectedSet(Data.Age31, Data.Age90), SortedIds(await ListVehiclesAsync("?make=TOYOTA&model=corolla")));
    }

    [Fact]
    public async Task Paging_is_stable_and_reports_totals()
    {
        var page2 = await ListVehiclesAsync("?sort=age&page=2&pageSize=2");

        Assert.Equal(7, page2.TotalItems);
        Assert.Equal(4, page2.TotalPages);
        Assert.Equal([31, 90], page2.Items.Select(vehicle => vehicle.AgeDays));
    }

    [Fact]
    public async Task Sort_by_priority_puts_the_most_urgent_car_first()
    {
        var page = await ListVehiclesAsync("?sort=-priority");
        var scores = page.Items.Select(vehicle => vehicle.PriorityScore).ToList();

        Assert.Equal(scores.OrderDescending(), scores);
        Assert.Equal(Data.Age200, page.Items[0].Id);
    }

    [Fact]
    public async Task Sold_vehicles_are_listed_on_request()
    {
        var soldPage = await ListVehiclesAsync("?status=sold");
        var vehicle = Assert.Single(soldPage.Items);
        Assert.Equal(Data.Sold, vehicle.Id);
        Assert.Equal(120, vehicle.AgeDays); // days in stock until it sold
        Assert.False(vehicle.IsAging);
    }

    [Theory]
    [InlineData("?pageSize=500", "pageSize")]
    [InlineData("?page=0", "page")]
    [InlineData("?minAge=10&maxAge=5", "minAge")]
    [InlineData("?ageBucket=100-200", "ageBucket")]
    [InlineData("?sort=colour", "sort")]
    [InlineData("?status=sold&aging=true", "status")]
    public async Task Invalid_queries_are_400_with_the_offending_field(string query, string field)
    {
        var response = await App.Client().GetAsync($"/api/v1/dealerships/{Data.DealerId}/vehicles{query}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.ReadJsonAsync();
        Assert.True(body.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task Unknown_dealership_is_404()
    {
        var response = await App.Client().GetAsync("/api/v1/dealerships/999/vehicles");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Summary_groups_stock_and_holding_cost_by_age_bucket()
    {
        var response = await App.Client().GetAsync($"/api/v1/dealerships/{Data.DealerId}/inventory-summary");
        var summary = await response.ReadAsync<InventorySummaryResponse>();

        Assert.Equal(7, summary.UnitsInStock);
        Assert.Equal(3, summary.AgingUnits);
        Assert.Equal(TestApp.Today, summary.AsOf);
        Assert.Equal(["0-30", "31-60", "61-90", "90+"], summary.Buckets.Select(bucket => bucket.Bucket));
        Assert.Equal([2, 1, 1, 3], summary.Buckets.Select(bucket => bucket.Units));
        Assert.Equal(Aging.HoldingCost(30_000m, TestData.Rate, 30), summary.Buckets[0].HoldingCost);
        Assert.Equal(summary.Buckets.Sum(bucket => bucket.HoldingCost), summary.HoldingCostToDate);
        Assert.Equal(summary.Buckets[3].HoldingCost, summary.AgingHoldingCostToDate);
        Assert.Equal(summary.AgingGrossMargin - summary.AgingHoldingCostToDate, summary.AgingNetMargin);
        Assert.Equal((int)Math.Floor(summary.AgingNetMargin / summary.AgingDailyCost), summary.AgingDaysUntilMarginGone);
        Assert.Equal(["no_plan", "proposed", "approved"], summary.AgingPlanCoverage.Select(stage => stage.Stage));
        Assert.Equal(summary.AgingUnits, summary.AgingPlanCoverage.Sum(stage => stage.Units));
        Assert.Equal(summary.AgingUnitsWithoutAction, summary.AgingPlanCoverage[0].Units);
        // The 200-day X3 has been past the 90-day line for 110 days and nobody has acted on it.
        Assert.Equal(110, summary.LongestAgingWithoutActionDays);
        Assert.Equal(summary.AgingDailyCost, summary.AgingPlanCoverage.Sum(stage => stage.DailyCost));
        // The daily cost is interest plus price erosion, and the interest part is reported on its own.
        Assert.True(summary.AgingDailyInterest > 0 && summary.AgingDailyInterest < summary.AgingDailyCost);
        Assert.True(summary.DailyInterest < summary.DailyCost);
    }

    [Fact]
    public async Task Summary_warns_about_vehicles_that_become_aging_within_14_days()
    {
        var summary = await (await App.Client().GetAsync($"/api/v1/dealerships/{Data.DealerId}/inventory-summary"))
            .ReadAsync<InventorySummaryResponse>();

        // Only the 90-day Corolla crosses the 90-day line in the next 14 days; the 91-day Ranger already has.
        Assert.Equal(new ApproachingAgingResponse(14, 1, 77, 90, Aging.DailyCost(20_000m, 22_000m, TestData.Rate, InventoryPolicy.Default)), summary.ApproachingAging);

        var listed = await ListVehiclesAsync($"?minAge={summary.ApproachingAging.MinAgeDays}&maxAge={summary.ApproachingAging.MaxAgeDays}");
        Assert.Equal([Data.Age90], listed.Items.Select(vehicle => vehicle.Id));
    }

    [Fact]
    public async Task Summary_shows_which_models_hold_the_aging_stock_and_how_fast_they_sell()
    {
        var summary = await (await App.Client().GetAsync($"/api/v1/dealerships/{Data.DealerId}/inventory-summary"))
            .ReadAsync<InventorySummaryResponse>();

        Assert.Equal(["X3", "Ranger", "Corolla"], summary.StockByModel.Select(model => model.Model));
        Assert.Equal(summary.UnitsInStock, summary.StockByModel.Sum(model => model.UnitsInStock));
        Assert.Equal(summary.AgingUnits, summary.StockByModel.Sum(model => model.AgingUnits));
        Assert.Equal(summary.AgingDailyCost, summary.StockByModel.Sum(model => model.AgingDailyCost));

        // Both X3s are aging and none sold here in 90 days.
        Assert.Equal(
            new ModelStockResponse("BMW", "X3", 2, 2, 2 * Aging.DailyCost(50_000m, 55_000m, TestData.Rate, InventoryPolicy.Default), null, 0, HoldOrdering: true),
            summary.StockByModel[0]);
        // Three Rangers in stock, one aging, one sold in the window: 3 / (1 / 90) = 270 days of supply.
        Assert.Equal(
            new ModelStockResponse("Ford", "Ranger", 3, 1, Aging.DailyCost(30_000m, 33_000m, TestData.Rate, InventoryPolicy.Default), 270m, 1, HoldOrdering: true),
            summary.StockByModel[1]);
    }

    [Fact]
    public async Task Vehicle_detail_explains_its_priority_and_suggests_a_transfer()
    {
        // X3s do not sell at Test Motors but sell well at Other Motors.
        var response = await App.Client().GetAsync($"/api/v1/vehicles/{Data.Age120}");
        var detail = await response.ReadAsync<VehicleDetailResponse>();

        Assert.Equal(detail.PriorityReasons.Sum(reason => reason.Points), detail.Vehicle.PriorityScore);
        Assert.Contains(detail.PriorityReasons, reason => reason.Code == "slow_model");
        Assert.Equal(ActionType.Transfer, detail.Recommendation!.Type);
        Assert.Equal(Data.OtherDealerId, detail.Recommendation.TargetDealershipId);
        Assert.StartsWith("Transfer to ", detail.Recommendation.Instruction);
        Assert.Equal(detail.Recommendation.Instruction, detail.Vehicle.RecommendedAction);
    }
}
