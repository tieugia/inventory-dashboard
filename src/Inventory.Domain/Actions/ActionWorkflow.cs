namespace Inventory.Domain.Actions;

public static class ActionWorkflow
{
    private static readonly Dictionary<ActionStatus, ActionStatus[]> AllowedTransitions = new()
    {
        [ActionStatus.Proposed] = [ActionStatus.Approved, ActionStatus.Cancelled],
        [ActionStatus.Approved] = [ActionStatus.Done, ActionStatus.Cancelled],
        [ActionStatus.Done] = [],
        [ActionStatus.Cancelled] = [],
    };

    public static bool IsOpen(ActionStatus status) =>
        status is ActionStatus.Proposed or ActionStatus.Approved;

    public static bool CanTransition(ActionStatus fromStatus, ActionStatus toStatus) =>
        AllowedTransitions[fromStatus].Contains(toStatus);

    public static IReadOnlyList<ActionStatus> NextStatuses(ActionStatus currentStatus) =>
        AllowedTransitions[currentStatus];
}
