using Inventory.Api.Http;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Vehicles;
using Inventory.Application.Vehicles.GetVehicle;

namespace Inventory.Api.Endpoints.Vehicles;

internal sealed class GetVehicleEndpoint : IEndpoint
{
    public void MapEndpoint(RouteGroupBuilder app)
    {
        app.MapGet("/vehicles/{vehicleId:int}",
                async (int vehicleId, IQueryHandler<GetVehicleByIdQuery, VehicleDetailResponse> handler, CancellationToken cancellationToken) =>
                {
                    var result = await handler.HandleAsync(new GetVehicleByIdQuery(vehicleId), cancellationToken);
                    return result.Match(Results.Ok, CustomResults.Problem);
                })
            .WithTags(Tags.Vehicles)
            .WithName("GetVehicle")
            .WithSummary("Vehicle with age, holding cost, priority reasons and a suggested next action.")
            .Produces<VehicleDetailResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
