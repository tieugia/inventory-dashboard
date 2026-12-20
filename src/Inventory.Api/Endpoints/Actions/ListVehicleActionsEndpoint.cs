using Inventory.Api.Http;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Actions;
using Inventory.Application.Actions.ListVehicleActions;

namespace Inventory.Api.Endpoints.Actions;

internal sealed class ListVehicleActionsEndpoint : IEndpoint
{
    public void MapEndpoint(RouteGroupBuilder app)
    {
        app.MapGet("/vehicles/{vehicleId:int}/actions",
                async (int vehicleId, IQueryHandler<ListVehicleActionsQuery, IReadOnlyList<ActionResponse>> handler, CancellationToken cancellationToken) =>
                {
                    var result = await handler.HandleAsync(new ListVehicleActionsQuery(vehicleId), cancellationToken);
                    return result.Match(Results.Ok, CustomResults.Problem);
                })
            .WithTags(Tags.Actions)
            .WithName("ListVehicleActions")
            .WithSummary("All actions ever logged for the vehicle, newest first.")
            .Produces<IReadOnlyList<ActionResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
