namespace Inventory.UnitTests.Domain.Vehicles;

public class VehicleSaleTests
{
    private static readonly DateOnly Stocked = new(2026, 3, 1);

    private static Vehicle InStock() => Vehicle.Create(
        Vin.From("SALEVIN0000000001"), new DealershipId(1), "Ford", "Ranger", 2025, Stocked,
        Money.From(30_000m), Money.From(33_000m), id: new VehicleId(1));

    [Fact]
    public void Selling_takes_the_vehicle_out_of_stock_on_the_sale_date()
    {
        var vehicle = InStock();

        Assert.True(vehicle.MarkSold(Stocked.AddDays(40)).IsSuccess);

        Assert.Equal(VehicleStatus.Sold, vehicle.Status);
        Assert.Equal(Stocked.AddDays(40), vehicle.SoldOn);
    }

    [Fact]
    public void A_vehicle_is_sold_once_and_not_before_it_arrived()
    {
        var early = InStock();
        Assert.True(early.MarkSold(Stocked.AddDays(-1)).IsFailure);
        Assert.Equal(VehicleStatus.InStock, early.Status);

        var sold = InStock();
        sold.MarkSold(Stocked);
        Assert.Equal("vehicle_not_in_stock", sold.MarkSold(Stocked.AddDays(1)).Error.Code);
    }
}
