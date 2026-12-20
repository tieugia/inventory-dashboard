using System.Diagnostics.Metrics;
using System.Text.Json;
using Inventory.Application.Abstractions.Observability;

namespace Inventory.Infrastructure.Observability;

public sealed class OpenTelemetryInventoryMetrics : IInventoryMetrics
{
    public const string MeterName = "Inventory";

    private readonly Counter<long> _created;
    private readonly Counter<long> _transitions;
    private readonly Counter<long> _rejected;

    public OpenTelemetryInventoryMetrics(IMeterFactory factory)
    {
        var meter = factory.Create(MeterName);
        _created = meter.CreateCounter<long>("inventory.actions.created", description: "Actions proposed for aging vehicles");
        _transitions = meter.CreateCounter<long>("inventory.actions.transitions", description: "Workflow status changes");
        _rejected = meter.CreateCounter<long>("inventory.actions.conflicts", description: "Rejected writes: stale ETag or a second open action");
    }

    public void ActionCreated(ActionType actionType) =>
        _created.Add(1, new KeyValuePair<string, object?>("type", TagValue(actionType)));

    public void ActionTransitioned(ActionStatus fromStatus, ActionStatus toStatus) => _transitions.Add(1,
        new KeyValuePair<string, object?>("from", TagValue(fromStatus)),
        new KeyValuePair<string, object?>("to", TagValue(toStatus)));

    public void WriteRejected(string reason) =>
        _rejected.Add(1, new KeyValuePair<string, object?>("reason", reason));

    private static string TagValue<TEnum>(TEnum value) where TEnum : struct, Enum =>
        JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());
}
