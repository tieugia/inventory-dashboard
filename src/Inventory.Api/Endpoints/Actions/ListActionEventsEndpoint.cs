using Inventory.Api.Http;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Actions;
using Inventory.Application.Actions.ListActionEvents;

namespace Inventory.Api.Endpoints.Actions;

internal sealed class ListActionEventsEndpoint : IEndpoint
{
    public void MapEndpoint(RouteGroupBuilder app)
    {
        app.MapGet("/actions/{actionId:long}/events",
                async (long actionId, IQueryHandler<ListActionEventsQuery, IReadOnlyList<ActionEventResponse>> handler, CancellationToken cancellationToken) =>
                {
                    var result = await handler.HandleAsync(new ListActionEventsQuery(actionId), cancellationToken);
                    return result.Match(Results.Ok, CustomResults.Problem);
                })
            .WithTags(Tags.Actions)
            .WithName("ListActionEvents")
            .WithSummary("Append-only audit trail: who changed the status, when, and why.")
            .Produces<IReadOnlyList<ActionEventResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
