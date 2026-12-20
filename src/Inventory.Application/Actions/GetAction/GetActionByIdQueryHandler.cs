using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Abstractions.Persistence;

namespace Inventory.Application.Actions.GetAction;

public sealed class GetActionByIdQueryHandler(IActionReadRepository actions)
    : IQueryHandler<GetActionByIdQuery, ActionResponse>
{
    public async Task<Result<ActionResponse>> HandleAsync(GetActionByIdQuery query, CancellationToken cancellationToken)
    {
        var actionId = new ActionId(query.ActionId);
        var action = await actions.GetByIdAsync(actionId, cancellationToken);
        return action is null ? ActionErrors.NotFound(actionId) : ActionMapper.ToResponse(action);
    }
}
