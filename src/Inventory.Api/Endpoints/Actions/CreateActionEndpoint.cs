using Inventory.Api.Http;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Actions;
using Inventory.Application.Actions.CreateAction;
using Inventory.Domain.Actions;

namespace Inventory.Api.Endpoints.Actions;

internal sealed class CreateActionEndpoint : IEndpoint
{
    public sealed record Request(ActionType? Type, string? Note, decimal? TargetPrice, int? TargetDealershipId);

    public void MapEndpoint(RouteGroupBuilder app)
    {
        app.MapPost("/vehicles/{vehicleId:int}/actions",
                async (int vehicleId, Request request,
                    ICommandHandler<CreateActionCommand, ActionResponse> handler,
                    HttpContext httpContext, LinkGenerator links, CancellationToken cancellationToken) =>
                {
                    var command = new CreateActionCommand(
                        vehicleId,
                        request.Type,
                        request.Note,
                        request.TargetPrice,
                        request.TargetDealershipId);

                    var result = await handler.HandleAsync(command, cancellationToken);
                    return result.Match(
                        action =>
                        {
                            httpContext.Response.Headers.ETag = ETags.For(action.Version);
                            var location = links.GetPathByName(httpContext, GetActionEndpoint.RouteName, new { actionId = action.Id });
                            return Results.Created(location, action);
                        },
                        CustomResults.Problem);
                })
            .RequireAuthorization()
            .WithTags(Tags.Actions)
            .WithName("CreateVehicleAction")
            .WithSummary("Propose an action for an aging vehicle. 422 if the vehicle is not aging, 409 if one is already open.")
            .Produces<ActionResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}
