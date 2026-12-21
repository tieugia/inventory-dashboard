using Inventory.Domain.Vehicles;
using Inventory.SharedKernel;

namespace Inventory.Domain.Actions;

public static class ActionErrors
{
    public static Error NotFound(ActionId actionId) =>
        Error.NotFound("action_not_found", $"Action {actionId.Value} was not found.");

    public static Error OpenActionExists(VehicleId vehicleId, ActionId? openActionId) =>
        Error.Conflict(
            "open_action_exists",
            $"Vehicle {vehicleId.Value} already has an open action; complete or cancel it first.",
            details: new Dictionary<string, object?> { ["openActionId"] = openActionId?.Value });

    public static Error InvalidTransition(ActionStatus fromStatus, ActionStatus toStatus, IReadOnlyList<ActionStatus> allowedNextStatuses) =>
        Error.Conflict(
            "invalid_transition",
            $"Cannot move an action from '{fromStatus}' to '{toStatus}'.",
            details: new Dictionary<string, object?>
            {
                ["currentStatus"] = fromStatus,
                ["allowedNextStatuses"] = allowedNextStatuses,
            });

    public static Error SelfApprovalNotAllowed(string actor) =>
        Error.BusinessRule(
            "self_approval_not_allowed",
            $"'{actor}' proposed this action, so someone else must approve it.");

    public static Error TransferTargetMissing(ActionId actionId) =>
        Error.BusinessRule(
            "transfer_target_missing",
            $"Transfer {actionId.Value} has no target dealership, so it cannot be completed. Cancel it and propose a transfer with a target.");

    public static Error PreconditionRequired =>
        Error.PreconditionRequired(
            "precondition_required",
            "Send If-Match with the action's current ETag so concurrent edits are not lost.");

    public static Error VersionMismatch(int currentVersion, ActionStatus currentStatus) =>
        Error.PreconditionFailed(
            "version_mismatch",
            "The action was changed by someone else. Reload it and retry with the new ETag.",
            details: new Dictionary<string, object?>
            {
                ["currentVersion"] = currentVersion,
                ["currentStatus"] = currentStatus,
            });
}
