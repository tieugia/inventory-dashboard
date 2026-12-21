using Inventory.Application.Abstractions.Authentication;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Abstractions.Observability;
using Inventory.Application.Abstractions.Persistence;
using Inventory.Application.Extensions;
using Inventory.Application.Vehicles.Insights;

namespace Inventory.Application.Actions.CreateAction;

public sealed class CreateActionCommandHandler(
    IVehicleRepository vehicles,
    IDealershipRepository dealerships,
    IActionRepository actions,
    IInventoryReadRepository inventoryReads,
    IUnitOfWork unitOfWork,
    IUserContext userContext,
    IInventoryMetrics metrics,
    TimeProvider clock) : ICommandHandler<CreateActionCommand, ActionResponse>
{
    public async Task<Result<ActionResponse>> HandleAsync(CreateActionCommand command, CancellationToken cancellationToken)
    {
        var vehicleId = new VehicleId(command.VehicleId);
        var vehicle = await vehicles.GetByIdAsync(vehicleId, cancellationToken);
        if (vehicle is null)
            return VehicleErrors.NotFound(vehicleId);

        DealershipId? targetDealershipId = command.TargetDealershipId is { } rawTargetId
            ? new DealershipId(rawTargetId)
            : null;

        var targetDealershipExists = targetDealershipId is not { } destinationId
                                     || await dealerships.ExistsAsync(destinationId, cancellationToken);

        var dealership = await dealerships.GetByIdAsync(vehicle.DealershipId, cancellationToken)
                         ?? throw new InvalidOperationException($"Vehicle {command.VehicleId} points to a missing dealership.");

        var openActionId = await vehicles.GetOpenActionIdAsync(vehicleId, cancellationToken);
        Money? targetPrice = command.TargetPrice is { } rawPrice ? Money.From(rawPrice) : null;

        var proposeResult = VehicleAction.Propose(
            vehicle,
            dealership,
            command.Type!.Value,
            command.Note.TrimToNull(),
            targetPrice,
            targetDealershipId,
            targetDealershipExists,
            openActionId,
            userContext.Actor,
            dealership.LocalToday(clock),
            clock.GetUtcNowMilliseconds());

        if (proposeResult.IsFailure)
            return proposeResult.Error;

        var action = proposeResult.Value;
        action.RecordSuggestion(await SuggestionForAsync(vehicle, dealership, cancellationToken));
        actions.Add(action);

        var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saveResult == SaveChangesResult.OpenActionConflict)
        {
            var latestOpenId = await vehicles.GetOpenActionIdAsync(vehicleId, cancellationToken);
            return ActionErrors.OpenActionExists(vehicleId, latestOpenId);
        }

        metrics.ActionCreated(action.Type);
        return ActionMapper.ToResponse(action);
    }

    // What the system suggests for this vehicle right now, worked out the same way the dashboard shows it.
    private async Task<ActionSuggestion?> SuggestionForAsync(Vehicle vehicle, Dealership dealership, CancellationToken cancellationToken)
    {
        var today = dealership.LocalToday(clock);
        var salesStats = await inventoryReads.GetModelStatsAsync(today.AddDays(-ModelStatsIndex.WindowDays), cancellationToken);
        var allDealerships = await inventoryReads.ListDealershipsAsync(cancellationToken);
        var dealershipStock = await inventoryReads.ListVehiclesAsync(new VehicleFilter(dealership.Id), cancellationToken);
        var record = dealershipStock.FirstOrDefault(item => item.Vehicle.Id == vehicle.Id);
        if (record is null) return null;

        var insights = DealershipInsights.Build(dealershipStock, dealership, today, new ModelStatsIndex(salesStats, allDealerships));
        return insights.For(record).Recommendation is { } recommendation
            ? new ActionSuggestion(
                recommendation.Type,
                recommendation.TargetPrice is { } price ? Money.From(price) : null,
                dealership.Policy.Version)
            : null;
    }
}
