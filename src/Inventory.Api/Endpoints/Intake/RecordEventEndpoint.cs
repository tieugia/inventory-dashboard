using Inventory.Api.Http;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Intake.RecordEvent;
using Inventory.Domain.Intake;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Endpoints.Intake;

internal sealed class RecordEventEndpoint : IEndpoint
{
    public const string IdempotencyHeader = "Idempotency-Key";
    public const string ReplayedHeader = "Idempotent-Replayed";

    public sealed record Request(
        InventoryEventType? Type,
        string? Vin,
        int? DealershipId,
        string? Make,
        string? Model,
        int? Year,
        string? Trim,
        DateOnly? StockedOn,
        decimal? CostPrice,
        decimal? ListPrice,
        DateOnly? SoldOn);

    public void MapEndpoint(RouteGroupBuilder app)
    {
        app.MapPost("/events",
                async (Request request,
                    [FromHeader(Name = IdempotencyHeader)] string? idempotencyKey,
                    ICommandHandler<RecordEventCommand, EventResponse> handler,
                    HttpContext httpContext, CancellationToken cancellationToken) =>
                {
                    var command = new RecordEventCommand(
                        idempotencyKey,
                        request.Type,
                        request.Vin,
                        request.DealershipId,
                        request.Make,
                        request.Model,
                        request.Year,
                        request.Trim,
                        request.StockedOn,
                        request.CostPrice,
                        request.ListPrice,
                        request.SoldOn);

                    var result = await handler.HandleAsync(command, cancellationToken);
                    return result.Match(
                        applied =>
                        {
                            httpContext.Response.Headers[ReplayedHeader] = applied.Replayed ? "true" : "false";
                            return Results.Ok(applied);
                        },
                        CustomResults.Problem);
                })
            .RequireAuthorization()
            .WithTags(Tags.Intake)
            .WithName("RecordInventoryEvent")
            .WithSummary("Record a vehicle_received or vehicle_sold event from a system of record. Safe to retry with the same Idempotency-Key.")
            .Produces<EventResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}
