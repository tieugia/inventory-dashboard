using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Abstractions.Persistence;

namespace Inventory.Application.Actions.ListActionEvents;

public sealed class ListActionEventsQueryHandler(IActionReadRepository actions)
    : IQueryHandler<ListActionEventsQuery, IReadOnlyList<ActionEventResponse>>
{
    public async Task<Result<IReadOnlyList<ActionEventResponse>>> HandleAsync(
        ListActionEventsQuery query, CancellationToken cancellationToken)
    {
        var actionId = new ActionId(query.ActionId);
        if (await actions.GetByIdAsync(actionId, cancellationToken) is null)
            return ActionErrors.NotFound(actionId);

        var events = await actions.ListEventsAsync(actionId, cancellationToken);
        return Result.Success<IReadOnlyList<ActionEventResponse>>(events.Select(ActionMapper.ToEventResponse).ToList());
    }
}
