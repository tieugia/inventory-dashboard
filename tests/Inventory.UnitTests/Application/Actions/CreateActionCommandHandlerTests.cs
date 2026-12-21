using Inventory.Application.Behaviors;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Actions;
using Inventory.Application.Actions.CreateAction;

namespace Inventory.UnitTests.Application.Actions;

public class CreateActionCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 30, 3, 0, 0, TimeSpan.Zero);
    private readonly RecordingMetrics _metrics = new();
    private readonly FakeUserContext _user = new("lan");
    private readonly InMemoryStore _store;
    private readonly ICommandHandler<CreateActionCommand, ActionResponse> _handler;

    public CreateActionCommandHandlerTests()
    {
        _store = new InMemoryStore();
        _store.Dealers.Add(Dealership.Create("Test", "UTC", 90, 0.1m, id: new DealershipId(1)));
        _store.Vehicles.Add(BuildVehicle(id: 1, ageDays: 120));
        _store.Vehicles.Add(BuildVehicle(id: 2, ageDays: 90));

        _handler = new MetricsDecorator.CommandHandler<CreateActionCommand, ActionResponse>(
            new ValidationDecorator.CommandHandler<CreateActionCommand, ActionResponse>(
                new CreateActionCommandHandler(_store, _store, _store, _store, _store, _user, _metrics, new FixedClock(Now)),
                [new CreateActionCommandValidator()]),
            _metrics);
    }

    private static Vehicle BuildVehicle(int id, int ageDays) => Vehicle.Create(
        vin: Vin.From($"VIN{id:D14}"),
        dealershipId: new DealershipId(1),
        make: "Ford",
        model: "Ranger",
        year: 2025,
        stockedOn: new DateOnly(2026, 6, 30).AddDays(-ageDays),
        costPrice: Money.From(30_000m),
        listPrice: Money.From(33_000m),
        id: new VehicleId(id));

    [Fact]
    public async Task Proposing_for_an_aging_vehicle_stores_the_action_and_counts_it()
    {
        var result = await _handler.HandleAsync(
            new CreateActionCommand(1, ActionType.Wholesale, " auction ", null, null), default);

        Assert.True(result.IsSuccess);
        Assert.Equal("auction", result.Value.Note);
        Assert.Equal("lan", result.Value.CreatedBy);
        Assert.Equal(Now, result.Value.CreatedAt);
        Assert.Single(_store.Actions);
        Assert.Equal(["created:wholesale"], _metrics.Calls);
    }

    [Fact]
    public async Task Vehicle_at_the_threshold_is_a_business_rule_error()
    {
        var result = await _handler.HandleAsync(
            new CreateActionCommand(2, ActionType.Promotion, null, null, null), default);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.BusinessRule, result.Error.Type);
        Assert.Equal("vehicle_not_aging", result.Error.Code);
        Assert.Empty(_store.Actions);
        Assert.Empty(_metrics.Calls);
    }

    [Fact]
    public async Task Losing_the_create_race_counts_only_the_rejection()
    {
        _store.LoseNextCreateRace = true;

        var result = await _handler.HandleAsync(
            new CreateActionCommand(1, ActionType.Wholesale, null, null, null), default);

        Assert.True(result.IsFailure);
        Assert.Equal("open_action_exists", result.Error.Code);
        Assert.Equal(["rejected:open_action_exists"], _metrics.Calls);
    }
}
