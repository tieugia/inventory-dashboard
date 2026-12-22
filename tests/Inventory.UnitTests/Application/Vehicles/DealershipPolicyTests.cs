using Inventory.Application.Abstractions.Persistence;
using Inventory.Application.Vehicles;
using Inventory.Application.Vehicles.GetInventorySummary;
using Inventory.Application.Vehicles.Insights;

namespace Inventory.UnitTests.Application.Vehicles;

/// <summary>
/// A dealership on another policy gets everything from that policy: the suggestion, the daily cost behind it, the
/// texts that explain it, the summary and the version on record. Nothing may fall back to the default numbers,
/// or the explanation would describe rules the suggestion was not made with.
/// </summary>
public class DealershipPolicyTests
{
    private static readonly DateOnly Today = new(2026, 6, 30);

    // A Ford Ranger 100 days in stock, 10 past the threshold: cost 30,000, list 33,000, floorplan 10% a year.
    // Interest is 8.22 a day. With the default ladder (1% every 15 days) price erosion is 22.00 a day.
    private static Dealership Dealer(InventoryPolicy? policy = null, int id = 1)
    {
        var dealership = Dealership.Create($"Store {id}", "UTC", agingThresholdDays: 90, floorplanRate: 0.10m, id: new DealershipId(id));
        if (policy is not null) dealership.UsePolicy(policy);
        return dealership;
    }

    private static VehicleRecord Ranger(Dealership dealership) => new(
        Vehicle.Create(
            vin: Vin.From("VIN00000000000001"),
            dealershipId: dealership.Id,
            make: "Ford",
            model: "Ranger",
            year: 2026,
            stockedOn: Today.AddDays(-100),
            costPrice: Money.From(30_000m),
            listPrice: Money.From(33_000m),
            id: new VehicleId(1)),
        null);

    // Sold 3 in 90 days with 1 in stock: 30 days of supply, so not slow under the default policy.
    private static ModelStatsIndex SellingWell(Dealership dealership) =>
        new([new ModelSalesStats(dealership.Id, "Ford", "Ranger", InStock: 1, SoldInWindow: 3)], [dealership]);

    private static (VehicleInsight Insight, RecommendationResponse Suggestion) Suggest(
        Dealership dealership, ModelStatsIndex index)
    {
        var record = Ranger(dealership);
        var insight = DealershipInsights.Build([record], dealership, Today, index).For(record);
        return (insight, InsightFormatter.FormatRecommendation(record.Vehicle, dealership, insight)!);
    }

    [Fact]
    public void A_steeper_price_ladder_raises_the_daily_cost_and_the_suggestion_and_its_text_follow()
    {
        var steeper = InventoryPolicy.Default with { Version = "test-steeper", StepReduction = 0.02m, StepDays = 10 };
        var onDefault = Dealer();
        var onSteeper = Dealer(steeper);

        var (usual, usualSuggestion) = Suggest(onDefault, SellingWell(onDefault));
        var (steep, steepSuggestion) = Suggest(onSteeper, SellingWell(onSteeper));

        // Erosion is 33,000 x 2% / 10 = 66.00 a day instead of 22.00.
        Assert.Equal(30.22m, usual.DailyCost);
        Assert.Equal(74.22m, steep.DailyCost);

        // 2,178 of margin left lasts 72 days at 30.22, but only 29 at 74.22: inside the 30-day horizon.
        Assert.Equal(ActionType.PriceReduction, usualSuggestion.Type);
        Assert.Equal(ActionType.Wholesale, steepSuggestion.Type);
        Assert.Contains("At 74.22 a day of interest and price erosion", steepSuggestion.Rationale);
        Assert.Contains("gone in 29 days", steepSuggestion.Rationale);
        // The cut needed to sell follows the steeper ladder too: 3% plus 2% for one 10-day step.
        Assert.Contains("5% price cut to 31,350", steepSuggestion.Rationale);

        Assert.Equal(InventoryPolicy.Default.Version, usualSuggestion.PolicyVersion);
        Assert.Equal("test-steeper", steepSuggestion.PolicyVersion);
    }

    [Fact]
    public void The_retail_horizon_in_the_expected_impact_is_the_dealerships()
    {
        var patient = InventoryPolicy.Default with { Version = "test-patient", RetailHorizonDays = 45 };
        var onDefault = Dealer();
        var onPatient = Dealer(patient);

        var (_, usual) = Suggest(onDefault, SellingWell(onDefault));
        var (_, longer) = Suggest(onPatient, SellingWell(onPatient));

        Assert.Equal(ActionType.PriceReduction, longer.Type);
        Assert.Contains("about $907 more if it takes 30 days", usual.ExpectedImpact);     // 30.22 x 30
        Assert.Contains("about $1,360 more if it takes 45 days", longer.ExpectedImpact);  // 30.22 x 45
    }

    [Fact]
    public void The_slow_line_decides_the_transfer_and_is_the_number_its_rationale_quotes()
    {
        var roomy = InventoryPolicy.Default with { Version = "test-roomy", SlowDaysSupply = 120m };

        // No Ranger sold here in 90 days. The other store holds 2 and sold 3: 60 days of supply today and exactly 90
        // once this unit arrives. Under the default line of 90 that is too slow to receive it; under 120 it is not.
        ModelStatsIndex Index(Dealership sender, Dealership receiver) => new(
            [
                new ModelSalesStats(sender.Id, "Ford", "Ranger", InStock: 1, SoldInWindow: 0),
                new ModelSalesStats(receiver.Id, "Ford", "Ranger", InStock: 2, SoldInWindow: 3),
            ],
            [sender, receiver]);

        var defaultSender = Dealer();
        var roomySender = Dealer(roomy);
        var receiver = Dealer(id: 2);

        var (_, usual) = Suggest(defaultSender, Index(defaultSender, receiver));
        var (_, moved) = Suggest(roomySender, Index(roomySender, receiver));

        Assert.NotEqual(ActionType.Transfer, usual.Type);
        Assert.Equal(ActionType.Transfer, moved.Type);
        Assert.Equal(2, moved.TargetDealershipId);
        Assert.Contains("stays below 120 at 90", moved.Rationale);
    }

    [Fact]
    public async Task The_inventory_summary_uses_the_dealerships_daily_cost_and_slow_line()
    {
        var strict = InventoryPolicy.Default with
        {
            Version = "test-strict", StepReduction = 0.02m, StepDays = 10, SlowDaysSupply = 20m,
        };

        async Task<InventorySummaryResponse> Summary(Dealership dealership)
        {
            var handler = new GetInventorySummaryQueryHandler(
                new OneDealershipReads(dealership, Ranger(dealership)),
                new FixedClock(new DateTimeOffset(2026, 6, 30, 12, 0, 0, TimeSpan.Zero)));
            var result = await handler.HandleAsync(new GetInventorySummaryQuery(dealership.Id.Value), CancellationToken.None);
            return result.Value;
        }

        var usual = await Summary(Dealer());
        var strictSummary = await Summary(Dealer(strict));

        Assert.Equal(30.22m, usual.DailyCost);
        Assert.Equal(74.22m, strictSummary.DailyCost);
        // 30 days of supply: fine under the default line of 90, too slow under 20, so stop ordering it.
        Assert.False(usual.StockByModel.Single().HoldOrdering);
        Assert.True(strictSummary.StockByModel.Single().HoldOrdering);
    }

    /// <summary>The read side for one dealership with one vehicle that sold 3 of its model in 90 days.</summary>
    private sealed class OneDealershipReads(Dealership dealership, VehicleRecord vehicle) : IInventoryReadRepository
    {
        public Task<IReadOnlyList<Dealership>> ListDealershipsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Dealership>>([dealership]);

        public Task<Dealership?> GetDealershipAsync(DealershipId dealershipId, CancellationToken cancellationToken) =>
            Task.FromResult<Dealership?>(dealershipId == dealership.Id ? dealership : null);

        public Task<IReadOnlyList<VehicleRecord>> ListVehiclesAsync(VehicleFilter filter, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<VehicleRecord>>([vehicle]);

        public Task<IReadOnlyList<ModelSalesStats>> GetModelStatsAsync(DateOnly soldOnOrAfter, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ModelSalesStats>>(
                [new ModelSalesStats(dealership.Id, "Ford", "Ranger", InStock: 1, SoldInWindow: 3)]);

        public Task<VehicleSearchPage> SearchVehiclesAsync(
            VehicleFilter filter, StoredSort sort, int offset, int limit, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<VehicleRecord?> GetVehicleAsync(VehicleId vehicleId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
