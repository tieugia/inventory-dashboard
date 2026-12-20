using Inventory.Api.Http;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Dealerships;
using Inventory.Application.Dealerships.GetDealership;

namespace Inventory.Api.Endpoints.Dealerships;

internal sealed class GetDealershipEndpoint : IEndpoint
{
    public void MapEndpoint(RouteGroupBuilder app)
    {
        app.MapGet("/dealerships/{dealershipId:int}",
                async (int dealershipId, IQueryHandler<GetDealershipByIdQuery, DealershipResponse> handler, CancellationToken cancellationToken) =>
                {
                    var result = await handler.HandleAsync(new GetDealershipByIdQuery(dealershipId), cancellationToken);
                    return result.Match(Results.Ok, CustomResults.Problem);
                })
            .WithTags(Tags.Dealerships)
            .WithName("GetDealership")
            .Produces<DealershipResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
