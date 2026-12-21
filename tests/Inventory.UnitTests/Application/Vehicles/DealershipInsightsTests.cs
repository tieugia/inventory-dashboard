using Inventory.Application.Abstractions.Persistence;
using Inventory.Application.Vehicles.Insights;

namespace Inventory.UnitTests.Application.Vehicles;

public class DealershipInsightsTests
{
    private static readonly DateOnly Today = new(2026, 6, 30);
    private static readonly Dealership Sender = Dealership.Create("Riverside", "UTC", 90, 0.095m, id: new DealershipId(1));
    private static readonly Dealership Receiver = Dealership.Create("Harbour", "UTC", 90, 0.081m, id: new DealershipId(2));

    private static VehicleRecord Cx5(int id, int ageDays, OpenActionRef? openAction = null) => new(
        Vehicle.Create(
            vin: Vin.From($"VIN{id:D14}"),
            dealershipId: Sender.Id,
            make: "Mazda",
            model: "CX-5",
            year: 2026,
            stockedOn: Today.AddDays(-ageDays),
            costPrice: Money.From(28_500m),
            listPrice: Money.From(32_200m),
            id: new VehicleId(id)),
        openAction);

    // The receiver holds 4 and sold 7 in 90 days: 51.4 days of supply today.
    // One more unit makes it 64.3, a second 77.1, a third 90.0, which is the slow line.
    private static ModelStatsIndex Index(int receiverInbound = 0) => new(
        [
            new ModelSalesStats(Sender.Id, "Mazda", "CX-5", InStock: 3, SoldInWindow: 0),
            new ModelSalesStats(Receiver.Id, "Mazda", "CX-5", InStock: 4, SoldInWindow: 7, InboundTransfers: receiverInbound),
        ],
        [Sender, Receiver]);

    private static ActionType[] RecommendedTypes(DealershipInsights insights, params VehicleRecord[] stock) =>
        stock.Select(record => insights.For(record).Recommendation!.Type).ToArray();

    [Fact]
    public void Three_aging_units_of_one_model_are_not_all_sent_to_the_same_dealership()
    {
        VehicleRecord[] stock = [Cx5(1, 100), Cx5(2, 140), Cx5(3, 120)];

        var insights = DealershipInsights.Build(stock, Sender, Today, Index());

        // Oldest first: the 140-day and 120-day units take the two slots, the 100-day unit gets a price cut.
        Assert.Equal(
            [ActionType.PriceReduction, ActionType.Transfer, ActionType.Transfer],
            RecommendedTypes(insights, stock));
        Assert.Equal(64.3m, insights.For(stock[1]).TransferOption!.DaysSupplyAfterTransfer);
        Assert.Equal(77.1m, insights.For(stock[2]).TransferOption!.DaysSupplyAfterTransfer);
    }

    [Fact]
    public void Transfers_that_are_already_proposed_use_up_the_room_at_the_receiving_dealership()
    {
        VehicleRecord[] stock = [Cx5(1, 100), Cx5(2, 140)];

        var insights = DealershipInsights.Build(stock, Sender, Today, Index(receiverInbound: 1));

        Assert.Equal([ActionType.PriceReduction, ActionType.Transfer], RecommendedTypes(insights, stock));
        Assert.Equal(77.1m, insights.For(stock[1]).TransferOption!.DaysSupplyAfterTransfer);
    }

    [Fact]
    public void A_vehicle_that_already_has_a_plan_does_not_take_a_slot_from_one_that_needs_it()
    {
        var planned = new OpenActionRef(new ActionId(1), ActionType.Promotion, ActionStatus.Proposed, 1, "lan");
        VehicleRecord[] stock = [Cx5(1, 170, planned), Cx5(2, 140), Cx5(3, 120)];

        var insights = DealershipInsights.Build(stock, Sender, Today, Index());

        Assert.Equal(ActionType.Transfer, insights.For(stock[1]).Recommendation!.Type);
        Assert.Equal(ActionType.Transfer, insights.For(stock[2]).Recommendation!.Type);
        Assert.Equal(ActionType.PriceReduction, insights.For(stock[0]).Recommendation!.Type);
    }

    [Fact]
    public void The_same_vehicle_gets_the_same_suggestion_whatever_order_the_stock_is_listed_in()
    {
        VehicleRecord[] stock = [Cx5(1, 100), Cx5(2, 140), Cx5(3, 120)];

        var forward = DealershipInsights.Build(stock, Sender, Today, Index());
        var reversed = DealershipInsights.Build(stock.Reverse(), Sender, Today, Index());

        Assert.Equal(RecommendedTypes(forward, stock), RecommendedTypes(reversed, stock));
    }

    [Theory]
    [InlineData(2025, true)]  // a 2025 car still in stock in 2026
    [InlineData(2026, false)]
    [InlineData(2027, false)] // next model year, delivered early
    public void A_vehicle_from_an_earlier_model_year_than_today_is_flagged(int modelYear, bool expected)
    {
        var record = new VehicleRecord(
            Vehicle.Create(
                vin: Vin.From("VIN00000000000099"),
                dealershipId: Sender.Id,
                make: "Mazda",
                model: "CX-5",
                year: modelYear,
                stockedOn: Today.AddDays(-40),
                costPrice: Money.From(28_500m),
                listPrice: Money.From(32_200m),
                id: new VehicleId(99)),
            null);

        Assert.Equal(expected, InsightCalculator.For(record, Sender, Today, Index()).IsPriorModelYear);
    }
}
