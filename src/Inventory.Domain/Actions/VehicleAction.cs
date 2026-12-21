using Inventory.Domain.Dealerships;
using Inventory.Domain.Vehicles;
using Inventory.SharedKernel;

namespace Inventory.Domain.Actions;

public sealed class VehicleAction : Entity
{
    private readonly List<ActionEvent> _events = [];

    private VehicleAction() { }

    public ActionId Id { get; private set; }
    public VehicleId VehicleId { get; private set; }
    public ActionType Type { get; private set; }
    public ActionStatus Status { get; private set; } = ActionStatus.Proposed;
    public string? Note { get; private set; }
    public Money? TargetPrice { get; private set; }
    public DealershipId? TargetDealershipId { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public int Version { get; private set; } = 1;

    public bool IsOpen => ActionWorkflow.IsOpen(Status);
    public IReadOnlyList<ActionStatus> AllowedNextStatuses => ActionWorkflow.NextStatuses(Status);
    public IReadOnlyCollection<ActionEvent> Events => _events.AsReadOnly();

    public static Result<VehicleAction> Propose(
        Vehicle vehicle,
        Dealership dealership,
        ActionType type,
        string? note,
        Money? targetPrice,
        DealershipId? targetDealershipId,
        bool targetDealershipExists,
        ActionId? existingOpenActionId,
        string actor,
        DateOnly localToday,
        DateTimeOffset occurredAt)
    {
        if (type == ActionType.PriceReduction && targetPrice is { } price && price >= vehicle.ListPrice)
            return VehicleErrors.TargetPriceNotBelowList(vehicle.ListPrice);

        if (targetDealershipId is { } destinationId)
        {
            if (destinationId == vehicle.DealershipId)
                return DealershipErrors.TargetSameAsCurrent;
            if (!targetDealershipExists)
                return DealershipErrors.TargetNotFound(destinationId);
        }

        if (vehicle.Status != VehicleStatus.InStock)
            return VehicleErrors.NotInStock(vehicle.Id);

        var ageDays = vehicle.AgeDays(localToday);
        if (!dealership.IsVehicleAging(ageDays))
            return VehicleErrors.NotAging(vehicle.Id, ageDays, dealership.AgingThresholdDays);

        if (existingOpenActionId is { } openId)
            return ActionErrors.OpenActionExists(vehicle.Id, openId);

        return Create(vehicle.Id, type, note, targetPrice, targetDealershipId, actor, occurredAt);
    }

    public static VehicleAction Create(
        VehicleId vehicleId,
        ActionType type,
        string? note,
        Money? targetPrice,
        DealershipId? targetDealershipId,
        string actor,
        DateTimeOffset occurredAt)
    {
        var action = new VehicleAction
        {
            VehicleId = vehicleId,
            Type = type,
            Status = ActionStatus.Proposed,
            Note = note,
            TargetPrice = targetPrice,
            TargetDealershipId = targetDealershipId,
            CreatedBy = actor,
            CreatedAt = occurredAt,
            UpdatedAt = occurredAt,
            Version = 1,
        };

        action._events.Add(ActionEvent.Create(ActionId.Empty, null, ActionStatus.Proposed, actor, note, occurredAt));
        return action;
    }

    public Result<ActionEvent> Transition(
        ActionStatus targetStatus,
        string actor,
        string? note,
        DateTimeOffset occurredAt)
    {
        if (!ActionWorkflow.CanTransition(Status, targetStatus))
            return ActionErrors.InvalidTransition(Status, targetStatus, AllowedNextStatuses);

        // Separation of duties: the person who proposed an action cannot be the one who approves it.
        if (targetStatus == ActionStatus.Approved && string.Equals(actor, CreatedBy, StringComparison.OrdinalIgnoreCase))
            return ActionErrors.SelfApprovalNotAllowed(actor);

        var fromStatus = Status;
        var auditEvent = ActionEvent.Create(Id, fromStatus, targetStatus, actor, note, occurredAt);
        _events.Add(auditEvent);

        Status = targetStatus;
        UpdatedAt = occurredAt;
        Version++;

        return auditEvent;
    }

    /// <summary>What the system suggested when this action was proposed, and the policy version that suggested it. Null when it had no suggestion.</summary>
    public ActionType? SuggestedType { get; private set; }
    public Money? SuggestedTargetPrice { get; private set; }
    public string? PolicyVersion { get; private set; }

    /// <summary>Whether the manager took the kind of action the system suggested. Null when there was no suggestion to follow.</summary>
    public bool? FollowedSuggestion => SuggestedType is { } suggested ? suggested == Type : null;

    /// <summary>Kept with the action so the suggestions can later be compared with what managers actually did.</summary>
    public void RecordSuggestion(Prioritization.ActionSuggestion? suggestion)
    {
        SuggestedType = suggestion?.Type;
        SuggestedTargetPrice = suggestion?.TargetPrice;
        PolicyVersion = suggestion?.PolicyVersion;
    }
}
