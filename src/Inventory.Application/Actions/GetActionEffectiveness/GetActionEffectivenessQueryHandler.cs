using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Abstractions.Persistence;

namespace Inventory.Application.Actions.GetActionEffectiveness;

/// <summary>
/// Reads every action of the dealership's vehicles with the vehicle's fate. An action is counted at the dealership
/// that holds the vehicle now, so a completed transfer is counted at the store that received it.
/// </summary>
public sealed class GetActionEffectivenessQueryHandler(
    IInventoryReadRepository inventoryReads,
    IActionReadRepository actionReads) : IQueryHandler<GetActionEffectivenessQuery, ActionEffectivenessResponse>
{
    public async Task<Result<ActionEffectivenessResponse>> HandleAsync(
        GetActionEffectivenessQuery query, CancellationToken cancellationToken)
    {
        var dealershipId = new DealershipId(query.DealershipId);
        var dealership = await inventoryReads.GetDealershipAsync(dealershipId, cancellationToken);
        if (dealership is null)
            return DealershipErrors.NotFound(dealershipId);

        var outcomes = await actionReads.ListOutcomesAsync(dealershipId, cancellationToken);
        var summary = ActionEffectiveness.Summarize(outcomes, dealership.TimeZone);
        return new ActionEffectivenessResponse(dealershipId.Value, dealership.Policy.Version, summary.Suggestions, summary.ByType);
    }
}
