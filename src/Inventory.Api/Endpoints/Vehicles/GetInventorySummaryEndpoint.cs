using Inventory.Api.Http;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Vehicles.GetInventorySummary;

namespace Inventory.Api.Endpoints.Vehicles;

internal sealed class GetInventorySummaryEndpoint : IEndpoint
{
    public void MapEndpoint(RouteGroupBuilder app)
    {
        app.MapGet("/dealerships/{dealershipId:int}/inventory-summary",
                async (int dealershipId, IQueryHandler<GetInventorySummaryQuery, InventorySummaryResponse> handler, CancellationToken cancellationToken) =>
                {
                    var result = await handler.HandleAsync(new GetInventorySummaryQuery(dealershipId), cancellationToken);
                    return result.Match(Results.Ok, CustomResults.Problem);
                })
            .WithTags(Tags.Vehicles)
            .WithName("GetInventorySummary")
            .WithSummary("Units, stock value and accrued floorplan cost per age bucket.")
            .Produces<InventorySummaryResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
