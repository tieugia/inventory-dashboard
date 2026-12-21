namespace Inventory.UnitTests.Domain.Actions;

public class ActionWorkflowTests
{
    private static readonly DateOnly Today = new(2026, 12, 18);
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 9, 0, 0, TimeSpan.Zero);

    private static Dealership Dealer() =>
        Dealership.Create("Test", "UTC", agingThresholdDays: 90, floorplanRate: 0.10m, id: new DealershipId(1));

    private static Vehicle AgingCar(decimal listPrice = 33_000m) =>
        Vehicle.Create(
            Vin.From("VIN00000000000001"),
            new DealershipId(1),
            "Ford",
            "Ranger",
            2025,
            Today.AddDays(-120),
            Money.From(30_000m),
            Money.From(listPrice),
            id: new VehicleId(1));

    [Theory]
    [InlineData(ActionStatus.Proposed, ActionStatus.Approved)]
    [InlineData(ActionStatus.Proposed, ActionStatus.Cancelled)]
    [InlineData(ActionStatus.Approved, ActionStatus.Done)]
    [InlineData(ActionStatus.Approved, ActionStatus.Cancelled)]
    public void Allowed_transitions(ActionStatus from, ActionStatus to) =>
        Assert.True(ActionWorkflow.CanTransition(from, to));

    [Theory]
    [InlineData(ActionStatus.Proposed, ActionStatus.Done)]      // must be approved first
    [InlineData(ActionStatus.Proposed, ActionStatus.Proposed)]
    [InlineData(ActionStatus.Approved, ActionStatus.Proposed)]  // no going back
    [InlineData(ActionStatus.Done, ActionStatus.Cancelled)]     // final
    [InlineData(ActionStatus.Cancelled, ActionStatus.Approved)] // final
    public void Rejected_transitions(ActionStatus from, ActionStatus to) =>
        Assert.False(ActionWorkflow.CanTransition(from, to));

    [Fact]
    public void Only_proposed_and_approved_are_open()
    {
        Assert.True(ActionWorkflow.IsOpen(ActionStatus.Proposed));
        Assert.True(ActionWorkflow.IsOpen(ActionStatus.Approved));
        Assert.False(ActionWorkflow.IsOpen(ActionStatus.Done));
        Assert.False(ActionWorkflow.IsOpen(ActionStatus.Cancelled));
    }

    [Theory]
    [InlineData("lan")]
    [InlineData("LAN")] // the same person, whatever the casing of the name
    public void The_person_who_proposed_an_action_cannot_approve_it(string approver)
    {
        var action = VehicleAction.Create(new VehicleId(1), ActionType.Wholesale, null, null, null, "lan", Now);

        var result = action.Transition(ActionStatus.Approved, approver, null, Now);

        Assert.True(result.IsFailure);
        Assert.Equal("self_approval_not_allowed", result.Error.Code);
        Assert.Equal(ActionStatus.Proposed, action.Status);
        Assert.Single(action.Events); // nothing was added to the audit trail
    }

    [Fact]
    public void The_proposer_can_still_cancel_their_own_action_and_complete_it_once_someone_else_approved()
    {
        var cancelled = VehicleAction.Create(new VehicleId(1), ActionType.Wholesale, null, null, null, "lan", Now);
        Assert.True(cancelled.Transition(ActionStatus.Cancelled, "lan", null, Now).IsSuccess);

        var completed = VehicleAction.Create(new VehicleId(1), ActionType.Wholesale, null, null, null, "lan", Now);
        Assert.True(completed.Transition(ActionStatus.Approved, "minh", null, Now).IsSuccess);
        Assert.True(completed.Transition(ActionStatus.Done, "lan", null, Now).IsSuccess);
    }

    [Fact]
    public void Propose_records_initial_event()
    {
        var result = VehicleAction.Propose(
            AgingCar(), Dealer(), ActionType.Wholesale, "auction", null, null, true, null, "lan", Today, Now);

        Assert.True(result.IsSuccess);
        var action = result.Value;
        Assert.Equal(ActionStatus.Proposed, action.Status);
        Assert.Equal(1, action.Version);
        var initialEvent = Assert.Single(action.Events);
        Assert.Null(initialEvent.FromStatus);
        Assert.Equal(ActionStatus.Proposed, initialEvent.ToStatus);
    }

    [Fact]
    public void Transition_bumps_version_and_records_event()
    {
        var action = VehicleAction.Create(new VehicleId(1), ActionType.Promotion, "initial", null, null, "lan", Now.AddHours(-1));

        var result = action.Transition(ActionStatus.Approved, "minh", "ok", Now);

        Assert.True(result.IsSuccess);
        var evt = result.Value;
        Assert.Equal(ActionStatus.Approved, action.Status);
        Assert.Equal(2, action.Version);
        Assert.Equal(Now, action.UpdatedAt);
        Assert.Equal(ActionStatus.Proposed, evt.FromStatus);
        Assert.Equal(ActionStatus.Approved, evt.ToStatus);
        Assert.Equal("minh", evt.Actor);
        Assert.Equal("ok", evt.Note);
        Assert.Equal(Now, evt.At);
        Assert.Same(evt, action.Events.Last());
    }

    [Fact]
    public void Invalid_transition_returns_conflict_error_and_leaves_action_untouched()
    {
        var action = VehicleAction.Create(new VehicleId(1), ActionType.Promotion, null, null, null, "lan", Now);

        var result = action.Transition(ActionStatus.Done, "minh", null, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal("invalid_transition", result.Error.Code);
        Assert.Equal(ActionStatus.Proposed, action.Status);
        Assert.Equal(1, action.Version);
    }

    [Fact]
    public void Vehicle_reduce_list_price_enforces_lower_positive_price()
    {
        var car = AgingCar(listPrice: 33_000m);

        Assert.True(car.ReduceListPrice(Money.From(35_000m)).IsFailure);
        Assert.Equal(Money.From(33_000m), car.ListPrice);

        Assert.True(car.ReduceListPrice(Money.From(31_500m)).IsSuccess);
        Assert.Equal(Money.From(31_500m), car.ListPrice);
    }

    [Fact]
    public void Value_objects_validate_invariants()
    {
        Assert.True(Vin.Create("short").IsFailure);
        Assert.Equal("VIN00000000000001", Vin.Create(" vin00000000000001 ").Value.Value);
        Assert.True(Money.Create(-1m).IsFailure);
        Assert.Equal(100m, Money.Create(100m).Value.Amount);
    }
}
