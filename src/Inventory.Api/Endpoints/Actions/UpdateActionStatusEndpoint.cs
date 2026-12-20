using Inventory.Api.Http;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Actions;
using Inventory.Application.Actions.UpdateActionStatus;
using Inventory.Domain.Actions;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Endpoints.Actions;

internal sealed class UpdateActionStatusEndpoint : IEndpoint
{
    public sealed record Request(ActionStatus? Status, string? Note);

    public void MapEndpoint(RouteGroupBuilder app)
    {
        app.MapPatch("/actions/{actionId:long}",
                async (long actionId, Request request,
                    [FromHeader(Name = ETags.IfMatchHeader)] string? ifMatch,
                    ICommandHandler<UpdateActionStatusCommand, ActionResponse> handler,
                    HttpContext httpContext, CancellationToken cancellationToken) =>
                {
                    var command = new UpdateActionStatusCommand(
                        actionId,
                        request.Status,
                        request.Note,
                        ETags.ParseIfMatch(ifMatch));

                    var result = await handler.HandleAsync(command, cancellationToken);
                    return result.Match(
                        action =>
                        {
                            httpContext.Response.Headers.ETag = ETags.For(action.Version);
                            return Results.Ok(action);
                        },
                        CustomResults.Problem);
                })
            .RequireAuthorization()
            .WithTags(Tags.Actions)
            .WithName("UpdateActionStatus")
            .WithSummary("Move the action along proposed -> approved -> done, or cancel it. Requires If-Match.")
            .WithDescription("428 without If-Match, 412 when the ETag is stale, 409 when the status change is not allowed.")
            .Accepts<Request>("application/json", "application/merge-patch+json")
            .Produces<ActionResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed)
            .ProducesProblem(StatusCodes.Status428PreconditionRequired);
    }
}
