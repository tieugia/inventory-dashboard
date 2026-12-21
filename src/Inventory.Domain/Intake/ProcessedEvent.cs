using Inventory.Domain.Actions;
using Inventory.SharedKernel;
using Inventory.Domain.Vehicles;

namespace Inventory.Domain.Intake;

/// <summary>What the systems of record (DMS, sales) tell the dashboard.</summary>
public enum InventoryEventType
{
    VehicleReceived,
    VehicleSold,
}

/// <summary>
/// One event that has been applied, kept under the sender's idempotency key. A retry with the same key is answered
/// from this row instead of being applied twice; the fingerprint catches a key reused for a different event.
/// </summary>
public sealed class ProcessedEvent
{
    public const int MaxKeyLength = 100;

    private ProcessedEvent() { }

    public string IdempotencyKey { get; private set; } = string.Empty;
    public InventoryEventType Type { get; private set; }
    public string Fingerprint { get; private set; } = string.Empty;
    public VehicleId VehicleId { get; private set; }
    public ActionId? ClosedActionId { get; private set; }
    public DateTimeOffset ProcessedAt { get; private set; }

    public static ProcessedEvent Create(
        string idempotencyKey, InventoryEventType type, string fingerprint, DateTimeOffset processedAt) => new()
    {
        IdempotencyKey = idempotencyKey,
        Type = type,
        Fingerprint = fingerprint,
        ProcessedAt = processedAt,
    };

    /// <summary>Filled in once the vehicle has an id, which for a new vehicle is after it is saved.</summary>
    public void RecordOutcome(VehicleId vehicleId, ActionId? closedActionId)
    {
        VehicleId = vehicleId;
        ClosedActionId = closedActionId;
    }
}

public static class IntakeErrors
{
    public static Error KeyReused(string idempotencyKey) =>
        Error.BusinessRule(
            "idempotency_key_reused",
            $"Idempotency-Key '{idempotencyKey}' was already used for a different event. Send a new key for a new event.");

    public static Error VinNotFound(Vin vin) =>
        Error.NotFound("vehicle_not_found", $"No vehicle with VIN {vin.Value} was found.");

    public static Error VinAlreadyKnown(Vin vin) =>
        Error.Conflict("vin_already_exists", $"A vehicle with VIN {vin.Value} already exists.");

    public static Error DealershipNotFound(int dealershipId) =>
        Error.NotFound("dealership_not_found", $"Dealership {dealershipId} was not found.");

    public static Error SavedByAnotherRequest =>
        Error.Conflict("event_conflict", "Another request changed the same vehicle or used the same key at the same time. Retry with the same Idempotency-Key.");
}
