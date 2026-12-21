using Inventory.Api.Http;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Vehicles.GetActionQueue;
using Inventory.SharedKernel;

namespace Inventory.Api.Endpoints.Vehicles;

internal sealed class GetActionQueueEndpoint : IEndpoint
{
    public sealed record Request(string? Stage, int? Page, int? PageSize);

    public void MapEndpoint(RouteGroupBuilder app)
    {
        app.MapGet("/dealerships/{dealershipId:int}/action-queue",
                async (int dealershipId, [AsParameters] Request request,
                    IQueryHandler<GetActionQueueQuery, ActionQueueResponse> handler,
                    CancellationToken cancellationToken) =>
                {
                    var query = new GetActionQueueQuery(dealershipId, request.Stage, request.Page, request.PageSize);
                    var result = await handler.HandleAsync(query, cancellationToken);
                    return result.Match(Results.Ok, CustomResults.Problem);
                })
            .WithTags(Tags.Vehicles)
            .WithName("GetActionQueue")
            .WithSummary("The aging vehicles of a dealership, most urgent first, paged, with the count at each workflow stage.")
            .WithDescription(
                "stage: all (default), needs_action (no open action), proposed, approved. " +
                "Ordered by priority score, then age. Only aging vehicles are in the queue.")
            .Produces<ActionQueueResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
