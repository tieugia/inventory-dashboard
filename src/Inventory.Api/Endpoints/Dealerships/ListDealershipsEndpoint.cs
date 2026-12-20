using Inventory.Api.Http;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Dealerships;
using Inventory.Application.Dealerships.ListDealerships;

namespace Inventory.Api.Endpoints.Dealerships;

internal sealed class ListDealershipsEndpoint : IEndpoint
{
    public void MapEndpoint(RouteGroupBuilder app)
    {
        app.MapGet("/dealerships",
                async (IQueryHandler<ListDealershipsQuery, IReadOnlyList<DealershipResponse>> handler, CancellationToken cancellationToken) =>
                {
                    var result = await handler.HandleAsync(new ListDealershipsQuery(), cancellationToken);
                    return result.Match(Results.Ok, CustomResults.Problem);
                })
            .WithTags(Tags.Dealerships)
            .WithName("ListDealerships")
            .WithSummary("List dealerships with their aging threshold, floorplan rate and local date.")
            .Produces<IReadOnlyList<DealershipResponse>>();
    }
}
