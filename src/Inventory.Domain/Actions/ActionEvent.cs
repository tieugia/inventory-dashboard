namespace Inventory.Domain.Actions;

public sealed class ActionEvent
{
    private ActionEvent() { }

    public ActionEventId Id { get; private set; }
    public ActionId ActionId { get; private set; }
    public ActionStatus? FromStatus { get; private set; }
    public ActionStatus ToStatus { get; private set; }
    public string Actor { get; private set; } = string.Empty;
    public string? Note { get; private set; }
    public DateTimeOffset At { get; private set; }

    internal static ActionEvent Create(
        ActionId actionId,
        ActionStatus? fromStatus,
        ActionStatus toStatus,
        string actor,
        string? note,
        DateTimeOffset at) => new()
    {
        ActionId = actionId,
        FromStatus = fromStatus,
        ToStatus = toStatus,
        Actor = actor,
        Note = note,
        At = at,
    };
}
