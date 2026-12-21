namespace Inventory.Application.Vehicles.GetActionQueue;

public static class ActionQueueStage
{
    public const string All = "all";
    public const string NeedsAction = "needs_action";
    public const string Proposed = "proposed";
    public const string Approved = "approved";

    public static bool IsAllowed(string? stage) =>
        Normalize(stage) is All or NeedsAction or Proposed or Approved;

    public static string Normalize(string? stage) =>
        string.IsNullOrWhiteSpace(stage) ? All : stage.Trim().ToLowerInvariant();

    /// <summary>The stage an aging vehicle is at: the status of its open action, or needs_action when it has none.</summary>
    public static string Of(ActionStatus? openActionStatus) => openActionStatus switch
    {
        ActionStatus.Proposed => Proposed,
        ActionStatus.Approved => Approved,
        _ => NeedsAction,
    };
}
