using Inventory.Application.Behaviors;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Actions;
using Inventory.Application.Actions.CreateAction;
using Inventory.Application.Actions.UpdateActionStatus;

namespace Inventory.UnitTests.Application.Actions;

public class UpdateActionStatusCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 30, 3, 0, 0, TimeSpan.Zero);
    private readonly RecordingMetrics _metrics = new();
    private readonly FakeUserContext _user = new("lan");
    private readonly InMemoryStore _store;
    private readonly ICommandHandler<CreateActionCommand, ActionResponse> _createHandler;
    private readonly ICommandHandler<UpdateActionStatusCommand, ActionResponse> _updateHandler;

    public UpdateActionStatusCommandHandlerTests()
    {
        _store = new InMemoryStore();
        _store.Dealers.Add(Dealership.Create("Test", "UTC", 90, 0.1m, id: new DealershipId(1)));
        _store.Dealers.Add(Dealership.Create("Other", "UTC", 90, 0.1m, id: new DealershipId(2)));
        _store.Vehicles.Add(Vehicle.Create(
            vin: Vin.From("VIN00000000000001"),
            dealershipId: new DealershipId(1),
            make: "Ford",
            model: "Ranger",
            year: 2025,
            stockedOn: new DateOnly(2026, 6, 30).AddDays(-120),
            costPrice: Money.From(30_000m),
            listPrice: Money.From(33_000m),
            id: new VehicleId(1)));

        var clock = new FixedClock(Now);
        _createHandler = new CreateActionCommandHandler(_store, _store, _store, _store, _store, _user, _metrics, clock);
        _updateHandler = new MetricsDecorator.CommandHandler<UpdateActionStatusCommand, ActionResponse>(
            new ValidationDecorator.CommandHandler<UpdateActionStatusCommand, ActionResponse>(
                new UpdateActionStatusCommandHandler(_store, _store, _store, _store, _store, _user, _metrics, clock),
                [new UpdateActionStatusCommandValidator()]),
            _metrics);
    }

    [Fact]
    public async Task Missing_expected_version_is_precondition_required()
    {
        _user.Actor = "minh";
        var result = await _updateHandler.HandleAsync(
            new UpdateActionStatusCommand(1, ActionStatus.Approved, null, null), default);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.PreconditionRequired, result.Error.Type);
    }

    [Fact]
    public async Task Losing_the_race_at_write_time_is_precondition_failed_even_if_the_read_matched()
    {
        var created = (await _createHandler.HandleAsync(
            new CreateActionCommand(1, ActionType.Promotion, null, null, null), default)).Value;
        _store.LoseNextUpdateRace = true;
        _user.Actor = "minh";

        var result = await _updateHandler.HandleAsync(
            new UpdateActionStatusCommand(created.Id, ActionStatus.Approved, null, 1), default);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.PreconditionFailed, result.Error.Type);
        Assert.Equal(["created:promotion", "rejected:version_mismatch"], _metrics.Calls);
    }

    [Fact]
    public async Task Completing_a_price_reduction_updates_the_vehicle_list_price()
    {
        var created = (await _createHandler.HandleAsync(
            new CreateActionCommand(1, ActionType.PriceReduction, null, 31_000m, null), default)).Value;
        _user.Actor = "minh";
        await _updateHandler.HandleAsync(
            new UpdateActionStatusCommand(created.Id, ActionStatus.Approved, null, 1), default);
        _user.Actor = "an";
        var completed = await _updateHandler.HandleAsync(
            new UpdateActionStatusCommand(created.Id, ActionStatus.Done, null, 2), default);

        Assert.True(completed.IsSuccess);
        Assert.Equal(ActionStatus.Done, completed.Value.Status);
        Assert.Equal(Money.From(31_000m), _store.Vehicles.Single(vehicle => vehicle.Id == new VehicleId(1)).ListPrice);
        Assert.Equal(3, _store.Events.Count);
        Assert.Equal(["created:pricereduction", "moved:proposed->approved", "moved:approved->done"], _metrics.Calls);
    }

    private async Task<Result<ActionResponse>> ProposeApproveAndCompleteAsync(CreateActionCommand command)
    {
        _user.Actor = "lan";
        var created = (await _createHandler.HandleAsync(command, default)).Value;
        _user.Actor = "minh";
        await _updateHandler.HandleAsync(new UpdateActionStatusCommand(created.Id, ActionStatus.Approved, null, 1), default);
        _user.Actor = "an";
        return await _updateHandler.HandleAsync(new UpdateActionStatusCommand(created.Id, ActionStatus.Done, null, 2), default);
    }

    [Fact]
    public async Task Completing_a_wholesale_takes_the_vehicle_out_of_stock_without_counting_it_as_a_retail_sale()
    {
        var completed = await ProposeApproveAndCompleteAsync(new CreateActionCommand(1, ActionType.Wholesale, null, null, null));

        Assert.True(completed.IsSuccess);
        var vehicle = _store.Vehicles.Single();
        Assert.Equal(VehicleStatus.Wholesaled, vehicle.Status);
        Assert.Equal(new DateOnly(2026, 6, 30), vehicle.SoldOn);
        Assert.Equal(120, vehicle.AgeDays(new DateOnly(2026, 12, 31))); // age stops on the day it left
    }

    [Fact]
    public async Task Completing_a_transfer_moves_the_vehicle_to_the_target_dealership_and_keeps_its_age()
    {
        var completed = await ProposeApproveAndCompleteAsync(new CreateActionCommand(1, ActionType.Transfer, null, null, 2));

        Assert.True(completed.IsSuccess);
        var vehicle = _store.Vehicles.Single();
        Assert.Equal(new DealershipId(2), vehicle.DealershipId);
        Assert.Equal(VehicleStatus.InStock, vehicle.Status);
        Assert.Equal(new DateOnly(2026, 6, 30).AddDays(-120), vehicle.StockedOn);
    }

    [Fact]
    public async Task A_transfer_without_a_target_dealership_cannot_be_completed()
    {
        var completed = await ProposeApproveAndCompleteAsync(new CreateActionCommand(1, ActionType.Transfer, null, null, null));

        Assert.True(completed.IsFailure);
        Assert.Equal("transfer_target_missing", completed.Error.Code);
        Assert.Equal(new DealershipId(1), _store.Vehicles.Single().DealershipId);
    }
}
