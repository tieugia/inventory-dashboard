using Inventory.Api.Http;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Actions.GetActionEffectiveness;
using Inventory.SharedKernel;

namespace Inventory.Api.Endpoints.Actions;

internal sealed class GetActionEffectivenessEndpoint : IEndpoint
{
    public void MapEndpoint(RouteGroupBuilder app)
    {
        app.MapGet("/dealerships/{dealershipId:int}/action-effectiveness",
                async (int dealershipId,
                    IQueryHandler<GetActionEffectivenessQuery, ActionEffectivenessResponse> handler,
                    CancellationToken cancellationToken) =>
                {
                    var result = await handler.HandleAsync(new GetActionEffectivenessQuery(dealershipId), cancellationToken);
                    return result.Match(Results.Ok, CustomResults.Problem);
                })
            .WithTags(Tags.Actions)
            .WithName("GetActionEffectiveness")
            .WithSummary("How often managers take the suggested kind of action, and per action type how many were done and how soon the vehicle then sold.")
            .Produces<ActionEffectivenessResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
