using Inventory.Application.Abstractions.Authentication;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Abstractions.Observability;
using Inventory.Application.Abstractions.Persistence;
using Inventory.Application.Extensions;

namespace Inventory.Application.Actions.UpdateActionStatus;

public sealed class UpdateActionStatusCommandHandler(
    IActionRepository actions,
    IActionReadRepository actionReads,
    IVehicleRepository vehicles,
    IDealershipRepository dealerships,
    IUnitOfWork unitOfWork,
    IUserContext userContext,
    IInventoryMetrics metrics,
    TimeProvider clock) : ICommandHandler<UpdateActionStatusCommand, ActionResponse>
{
    public async Task<Result<ActionResponse>> HandleAsync(
        UpdateActionStatusCommand command, CancellationToken cancellationToken)
    {
        if (command.ExpectedVersion is null)
            return ActionErrors.PreconditionRequired;

        var actionId = new ActionId(command.ActionId);
        var action = await actions.GetByIdAsync(actionId, cancellationToken);
        if (action is null)
            return ActionErrors.NotFound(actionId);

        if (action.Version != command.ExpectedVersion.Value)
            return ActionErrors.VersionMismatch(action.Version, action.Status);

        var fromStatus = action.Status;
        var transitionResult = action.Transition(
            command.Status!.Value,
            userContext.Actor,
            command.Note.TrimToNull(),
            clock.GetUtcNowMilliseconds());

        if (transitionResult.IsFailure)
            return transitionResult.Error;

        if (action.Status == ActionStatus.Done)
        {
            var outcomeResult = await ApplyOutcomeToVehicleAsync(action, cancellationToken);
            if (outcomeResult.IsFailure)
                return outcomeResult.Error;
        }

        var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saveResult == SaveChangesResult.ConcurrencyConflict)
        {
            var latestAction = await actionReads.GetByIdAsync(actionId, cancellationToken);
            return latestAction is null
                ? ActionErrors.NotFound(actionId)
                : ActionErrors.VersionMismatch(latestAction.Version, latestAction.Status);
        }

        metrics.ActionTransitioned(fromStatus, action.Status);
        return ActionMapper.ToResponse(action);
    }

    private async Task<Result> ApplyOutcomeToVehicleAsync(VehicleAction action, CancellationToken cancellationToken)
    {
        if (action.Type is not (ActionType.PriceReduction or ActionType.Wholesale or ActionType.Transfer))
            return Result.Success();

        var vehicle = await vehicles.GetByIdAsync(action.VehicleId, cancellationToken)
                      ?? throw new InvalidOperationException($"Action {action.Id.Value} points to a missing vehicle.");

        switch (action.Type)
        {
            case ActionType.PriceReduction:
                return action.TargetPrice is { } targetPrice ? vehicle.ReduceListPrice(targetPrice) : Result.Success();

            case ActionType.Wholesale:
                var dealership = await dealerships.GetByIdAsync(vehicle.DealershipId, cancellationToken)
                                 ?? throw new InvalidOperationException($"Vehicle {vehicle.Id.Value} points to a missing dealership.");
                return vehicle.MarkWholesaled(dealership.LocalToday(clock));

            default:
                return action.TargetDealershipId is { } targetDealershipId
                    ? vehicle.TransferTo(targetDealershipId)
                    : ActionErrors.TransferTargetMissing(action.Id);
        }
    }
}
