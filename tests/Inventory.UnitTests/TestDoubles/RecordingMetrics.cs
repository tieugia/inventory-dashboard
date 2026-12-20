using Inventory.Application.Abstractions.Observability;

namespace Inventory.UnitTests.TestDoubles;

internal sealed class RecordingMetrics : IInventoryMetrics
{
    public List<string> Calls { get; } = [];

    public void ActionCreated(ActionType actionType) =>
        Calls.Add($"created:{actionType.ToString().ToLowerInvariant()}");

    public void ActionTransitioned(ActionStatus fromStatus, ActionStatus toStatus) =>
        Calls.Add($"moved:{fromStatus.ToString().ToLowerInvariant()}->{toStatus.ToString().ToLowerInvariant()}");

    public void WriteRejected(string reason) =>
        Calls.Add($"rejected:{reason}");
}
