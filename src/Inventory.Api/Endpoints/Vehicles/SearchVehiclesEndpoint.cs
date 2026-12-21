using Inventory.Api.Http;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Vehicles;
using Inventory.Application.Vehicles.SearchVehicles;
using Inventory.SharedKernel;

namespace Inventory.Api.Endpoints.Vehicles;

internal sealed class SearchVehiclesEndpoint : IEndpoint
{
    public sealed record Request(
        string? Make,
        string? Model,
        int? MinAge,
        int? MaxAge,
        string? AgeBucket,
        bool? Aging,
        string? Status,
        string? Sort,
        int? Page,
        int? PageSize);

    public void MapEndpoint(RouteGroupBuilder app)
    {
        app.MapGet("/dealerships/{dealershipId:int}/vehicles",
                async (int dealershipId, [AsParameters] Request request,
                    IQueryHandler<SearchVehiclesQuery, PagedResult<VehicleSummaryResponse>> handler,
                    CancellationToken cancellationToken) =>
                {
                    var query = new SearchVehiclesQuery(
                        dealershipId,
                        request.Make,
                        request.Model,
                        request.MinAge,
                        request.MaxAge,
                        request.AgeBucket,
                        request.Aging,
                        request.Status,
                        request.Sort,
                        request.Page,
                        request.PageSize);

                    var result = await handler.HandleAsync(query, cancellationToken);
                    return result.Match(Results.Ok, CustomResults.Problem);
                })
            .WithTags(Tags.Vehicles)
            .WithName("SearchVehicles")
            .WithSummary("Filterable, sortable, paged list of a dealership's vehicles.")
            .WithDescription(
                "Filters: make, model (case-insensitive), minAge/maxAge (days, inclusive), ageBucket (0-30, 31-60, 61-90, 90+), " +
                "aging (true = older than the dealership's threshold), status (in_stock, sold, wholesaled, all). " +
                "sort: age, stockedOn, listPrice, costPrice, year, make, holdingCost, priority; prefix '-' for descending. Default -age.")
            .Produces<PagedResult<VehicleSummaryResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
