namespace Inventory.Application.Actions;

internal static class ActionMapper
{
    public static ActionResponse ToResponse(VehicleAction action) => new(
        action.Id.Value,
        action.VehicleId.Value,
        action.Type,
        action.Status,
        action.Note,
        action.TargetPrice?.Amount,
        action.TargetDealershipId?.Value,
        action.CreatedBy,
        action.CreatedAt,
        action.UpdatedAt,
        action.Version,
        action.AllowedNextStatuses,
        action.SuggestedType,
        action.PolicyVersion,
        action.FollowedSuggestion);

    public static ActionEventResponse ToEventResponse(ActionEvent auditEvent) => new(
        auditEvent.Id.Value,
        auditEvent.FromStatus,
        auditEvent.ToStatus,
        auditEvent.Actor,
        auditEvent.Note,
        auditEvent.At);
}
