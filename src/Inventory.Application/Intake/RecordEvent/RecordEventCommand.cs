using Inventory.Application.Abstractions.Messaging;
using Inventory.Domain.Intake;

namespace Inventory.Application.Intake.RecordEvent;

/// <summary>One event from a system of record. Which fields are needed depends on the type.</summary>
public sealed record RecordEventCommand(
    string? IdempotencyKey,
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
    DateOnly? SoldOn) : ICommand<EventResponse>;

/// <param name="Replayed">True when this key was already applied and the stored outcome is returned unchanged.</param>
public sealed record EventResponse(
    InventoryEventType Type,
    int VehicleId,
    long? ClosedActionId,
    DateTimeOffset ProcessedAt,
    bool Replayed);
