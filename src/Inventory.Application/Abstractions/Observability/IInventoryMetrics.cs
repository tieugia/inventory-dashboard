namespace Inventory.Application.Abstractions.Observability;

public interface IInventoryMetrics
{
    void ActionCreated(ActionType actionType);
    void ActionTransitioned(ActionStatus fromStatus, ActionStatus toStatus);
    void WriteRejected(string reason);
}
