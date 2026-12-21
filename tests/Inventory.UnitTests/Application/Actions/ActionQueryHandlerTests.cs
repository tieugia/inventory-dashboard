using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Actions;
using Inventory.Application.Actions.CreateAction;
using Inventory.Application.Actions.GetAction;
using Inventory.Application.Actions.ListVehicleActions;
using Inventory.Application.Actions.ListActionEvents;
using Inventory.Application.Actions.UpdateActionStatus;

namespace Inventory.UnitTests.Application.Actions;

public class ActionQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 30, 3, 0, 0, TimeSpan.Zero);
    private readonly InMemoryStore _store = new();
    private readonly FakeUserContext _user = new("lan");
    private readonly IQueryHandler<GetActionByIdQuery, ActionResponse> _getHandler;
    private readonly IQueryHandler<ListVehicleActionsQuery, IReadOnlyList<ActionResponse>> _listByVehicleHandler;
    private readonly IQueryHandler<ListActionEventsQuery, IReadOnlyList<ActionEventResponse>> _listEventsHandler;
    private readonly ICommandHandler<CreateActionCommand, ActionResponse> _createHandler;
    private readonly ICommandHandler<UpdateActionStatusCommand, ActionResponse> _updateHandler;

    public ActionQueryHandlerTests()
    {
        _store.Dealers.Add(Dealership.Create("Test", "UTC", 90, 0.1m, id: new DealershipId(1)));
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

        var metrics = new RecordingMetrics();
        var clock = new FixedClock(Now);
        _getHandler = new GetActionByIdQueryHandler(_store);
        _listByVehicleHandler = new ListVehicleActionsQueryHandler(_store, _store);
        _listEventsHandler = new ListActionEventsQueryHandler(_store);
        _createHandler = new CreateActionCommandHandler(_store, _store, _store, _store, _store, _user, metrics, clock);
        _updateHandler = new UpdateActionStatusCommandHandler(_store, _store, _store, _store, _store, _user, metrics, clock);
    }

    [Fact]
    public async Task GetById_returns_action_when_found_and_not_found_when_missing()
    {
        var created = (await _createHandler.HandleAsync(
            new CreateActionCommand(1, ActionType.Promotion, "weekend ad", null, null), default)).Value;

        var found = await _getHandler.HandleAsync(new GetActionByIdQuery(created.Id), default);
        var missing = await _getHandler.HandleAsync(new GetActionByIdQuery(999), default);

        Assert.True(found.IsSuccess);
        Assert.Equal(created.Id, found.Value.Id);
        Assert.Equal("weekend ad", found.Value.Note);
        Assert.Equal([ActionStatus.Approved, ActionStatus.Cancelled], found.Value.AllowedNextStatuses);

        Assert.True(missing.IsFailure);
        Assert.Equal(ErrorType.NotFound, missing.Error.Type);
        Assert.Equal("action_not_found", missing.Error.Code);
    }

    [Fact]
    public async Task ListByVehicle_returns_actions_or_not_found_for_missing_vehicle()
    {
        var created = (await _createHandler.HandleAsync(
            new CreateActionCommand(1, ActionType.Wholesale, null, null, null), default)).Value;

        var found = await _listByVehicleHandler.HandleAsync(new ListVehicleActionsQuery(1), default);
        var missing = await _listByVehicleHandler.HandleAsync(new ListVehicleActionsQuery(999), default);

        Assert.True(found.IsSuccess);
        var single = Assert.Single(found.Value);
        Assert.Equal(created.Id, single.Id);

        Assert.True(missing.IsFailure);
        Assert.Equal(ErrorType.NotFound, missing.Error.Type);
        Assert.Equal("vehicle_not_found", missing.Error.Code);
    }

    [Fact]
    public async Task ListEvents_returns_audit_trail_or_not_found_for_missing_action()
    {
        var created = (await _createHandler.HandleAsync(
            new CreateActionCommand(1, ActionType.Promotion, "initial", null, null), default)).Value;
        _user.Actor = "minh";
        await _updateHandler.HandleAsync(
            new UpdateActionStatusCommand(created.Id, ActionStatus.Approved, "go", 1), default);

        var found = await _listEventsHandler.HandleAsync(new ListActionEventsQuery(created.Id), default);
        var missing = await _listEventsHandler.HandleAsync(new ListActionEventsQuery(999), default);

        Assert.True(found.IsSuccess);
        Assert.Equal(
            [(null, ActionStatus.Proposed, "lan"), (ActionStatus.Proposed, ActionStatus.Approved, "minh")],
            found.Value.Select(auditEvent => (auditEvent.FromStatus, auditEvent.ToStatus, auditEvent.Actor)));

        Assert.True(missing.IsFailure);
        Assert.Equal(ErrorType.NotFound, missing.Error.Type);
        Assert.Equal("action_not_found", missing.Error.Code);
    }
}
