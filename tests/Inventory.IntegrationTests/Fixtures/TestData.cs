namespace Inventory.IntegrationTests.Fixtures;

/// <summary>Ids of the seeded vehicles, named by what makes them interesting.</summary>
public sealed record TestData(
    int DealerId,
    int OtherDealerId,
    int Age0,
    int Age30,
    int Age31,
    int Age90,
    int Age91,
    int Age120,
    int Age200,
    int Sold)
{
    public const int Threshold = 90;
    public const decimal Rate = 0.10m;

    public static async Task<TestData> SeedAsync(TestApp app) => await app.InDbAsync(async db =>
    {
        var dealer = Dealership.Create("Test Motors", "Asia/Ho_Chi_Minh", Threshold, Rate);
        var other = Dealership.Create("Other Motors", "Europe/London", 90, 0.07m);
        db.AddRange(dealer, other);
        await db.SaveChangesAsync();

        var sequence = 0;
        Vehicle BuildVehicle(
            Dealership owner, string make, string model, int ageDays,
            decimal cost = 30_000m, decimal list = 33_000m, int? soldDaysAgo = null) => Vehicle.Create(
            vin: Vin.From($"TESTVIN{++sequence:D10}"),
            dealershipId: owner.Id,
            make: make,
            model: model,
            year: 2025,
            stockedOn: TestApp.Today.AddDays(-ageDays),
            costPrice: Money.From(cost),
            listPrice: Money.From(list),
            status: soldDaysAgo is null ? VehicleStatus.InStock : VehicleStatus.Sold,
            soldOn: soldDaysAgo is null ? null : TestApp.Today.AddDays(-soldDaysAgo.Value));

        var age0 = BuildVehicle(dealer, "Ford", "Ranger", 0);
        var age30 = BuildVehicle(dealer, "Ford", "Ranger", 30);
        var age31 = BuildVehicle(dealer, "Toyota", "Corolla", 31, 20_000m, 22_000m);
        var age90 = BuildVehicle(dealer, "Toyota", "Corolla", 90, 20_000m, 22_000m);
        var age91 = BuildVehicle(dealer, "Ford", "Ranger", 91);
        var age120 = BuildVehicle(dealer, "BMW", "X3", 120, 50_000m, 55_000m);
        var age200 = BuildVehicle(dealer, "BMW", "X3", 200, 50_000m, 55_000m);
        var sold = BuildVehicle(dealer, "Ford", "Ranger", 130, soldDaysAgo: 10);
        db.Vehicles.AddRange(age0, age30, age31, age90, age91, age120, age200, sold);

        // The other dealership sells X3s quickly: a transfer target.
        db.Vehicles.Add(BuildVehicle(other, "BMW", "X3", 5, 50_000m, 55_000m));
        for (var i = 0; i < 6; i++)
            db.Vehicles.Add(BuildVehicle(other, "BMW", "X3", 60, 50_000m, 55_000m, soldDaysAgo: 5 + i * 10));

        await db.SaveChangesAsync();
        return new TestData(
            dealer.Id.Value,
            other.Id.Value,
            age0.Id.Value,
            age30.Id.Value,
            age31.Id.Value,
            age90.Id.Value,
            age91.Id.Value,
            age120.Id.Value,
            age200.Id.Value,
            sold.Id.Value);
    });
}
