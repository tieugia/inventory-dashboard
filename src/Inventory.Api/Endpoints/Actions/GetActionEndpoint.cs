using Inventory.Api.Http;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Actions;
using Inventory.Application.Actions.GetAction;

namespace Inventory.Api.Endpoints.Actions;

internal sealed class GetActionEndpoint : IEndpoint
{
    public const string RouteName = "GetAction";

    public void MapEndpoint(RouteGroupBuilder app)
    {
        app.MapGet("/actions/{actionId:long}",
                async (long actionId, IQueryHandler<GetActionByIdQuery, ActionResponse> handler,
                    HttpContext httpContext, CancellationToken cancellationToken) =>
                {
                    var result = await handler.HandleAsync(new GetActionByIdQuery(actionId), cancellationToken);
                    return result.Match(
                        action =>
                        {
                            httpContext.Response.Headers.ETag = ETags.For(action.Version);
                            return Results.Ok(action);
                        },
                        CustomResults.Problem);
                })
            .WithTags(Tags.Actions)
            .WithName(RouteName)
            .WithSummary("The action with its ETag; send that ETag back in If-Match to change it.")
            .Produces<ActionResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
