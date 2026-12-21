using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inventory.Application.Abstractions.Authentication;
using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Abstractions.Persistence;
using Inventory.Application.Extensions;
using Inventory.Domain.Intake;

namespace Inventory.Application.Intake.RecordEvent;

/// <summary>
/// Applies an event from a system of record exactly once. The idempotency key is saved in the same transaction as
/// the change, so a retry after a timeout returns the first outcome instead of adding a second vehicle or sale.
/// </summary>
public sealed class RecordEventCommandHandler(
    IEventIntakeStore store,
    IDealershipRepository dealerships,
    IUserContext userContext,
    TimeProvider clock) : ICommandHandler<RecordEventCommand, EventResponse>
{
    public async Task<Result<EventResponse>> HandleAsync(RecordEventCommand command, CancellationToken cancellationToken)
    {
        var key = command.IdempotencyKey!.Trim();
        var type = command.Type!.Value;
        var vin = Vin.From(command.Vin!);
        var fingerprint = Fingerprint(command, vin);

        if (await store.FindProcessedAsync(key, cancellationToken) is { } earlier)
        {
            return earlier.Fingerprint == fingerprint
                ? ToResponse(earlier, replayed: true)
                : IntakeErrors.KeyReused(key);
        }

        var processedEvent = ProcessedEvent.Create(key, type, fingerprint, clock.GetUtcNowMilliseconds());
        var outcome = type == InventoryEventType.VehicleReceived
            ? await ReceiveAsync(command, vin, cancellationToken)
            : await SellAsync(command, vin, processedEvent.ProcessedAt, cancellationToken);
        if (outcome.IsFailure)
            return outcome.Error;

        var (vehicle, closedActionId) = outcome.Value;
        store.Add(processedEvent);
        if (!await store.TrySaveAsync(() => vehicle.Id, processedEvent, closedActionId, cancellationToken))
            return IntakeErrors.SavedByAnotherRequest;

        return ToResponse(processedEvent, replayed: false);
    }

    private async Task<Result<(Vehicle Vehicle, ActionId? ClosedActionId)>> ReceiveAsync(
        RecordEventCommand command, Vin vin, CancellationToken cancellationToken)
    {
        var dealership = await dealerships.GetByIdAsync(new DealershipId(command.DealershipId!.Value), cancellationToken);
        if (dealership is null)
            return IntakeErrors.DealershipNotFound(command.DealershipId.Value);

        if (await store.FindVehicleByVinAsync(vin, cancellationToken) is not null)
            return IntakeErrors.VinAlreadyKnown(vin);

        var today = dealership.LocalToday(clock);
        var stockedOn = command.StockedOn ?? today;
        if (stockedOn > today)
            return Error.Validation("stockedOn", "Cannot be in the future.");

        var vehicle = Vehicle.Create(
            vin,
            dealership.Id,
            command.Make!.Trim(),
            command.Model!.Trim(),
            command.Year!.Value,
            stockedOn,
            Money.From(command.CostPrice!.Value),
            Money.From(command.ListPrice!.Value),
            command.Trim.TrimToNull());
        store.Add(vehicle);
        return (vehicle, null);
    }

    private async Task<Result<(Vehicle Vehicle, ActionId? ClosedActionId)>> SellAsync(
        RecordEventCommand command, Vin vin, DateTimeOffset occurredAt, CancellationToken cancellationToken)
    {
        var vehicle = await store.FindVehicleByVinAsync(vin, cancellationToken);
        if (vehicle is null)
            return IntakeErrors.VinNotFound(vin);

        var dealership = await dealerships.GetByIdAsync(vehicle.DealershipId, cancellationToken)
                         ?? throw new InvalidOperationException($"Vehicle {vehicle.Id.Value} points to a missing dealership.");
        var today = dealership.LocalToday(clock);
        var soldOn = command.SoldOn ?? today;
        if (soldOn > today)
            return Error.Validation("soldOn", "Cannot be in the future.");

        var soldResult = vehicle.MarkSold(soldOn);
        if (soldResult.IsFailure)
            return soldResult.Error;

        // A sold vehicle needs no action any more: close the open one so it leaves the queue with a reason on record.
        var openAction = await store.FindOpenActionAsync(vehicle.Id, cancellationToken);
        if (openAction is not null)
        {
            var closeResult = openAction.Transition(
                ActionStatus.Cancelled,
                userContext.Actor,
                $"Vehicle sold on {soldOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.",
                occurredAt);
            if (closeResult.IsFailure)
                return closeResult.Error;
        }

        return (vehicle, openAction?.Id);
    }

    private static EventResponse ToResponse(ProcessedEvent processedEvent, bool replayed) => new(
        processedEvent.Type,
        processedEvent.VehicleId.Value,
        processedEvent.ClosedActionId?.Value,
        processedEvent.ProcessedAt,
        replayed);

    // The same key with different content is a sender bug, not a retry: the fingerprint tells the two apart.
    private static string Fingerprint(RecordEventCommand command, Vin vin)
    {
        var canonical = string.Join('|',
            command.Type,
            vin.Value,
            command.DealershipId?.ToString(CultureInfo.InvariantCulture),
            command.Make?.Trim(),
            command.Model?.Trim(),
            command.Year?.ToString(CultureInfo.InvariantCulture),
            command.Trim.TrimToNull(),
            command.StockedOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            command.CostPrice?.ToString("0.00", CultureInfo.InvariantCulture),
            command.ListPrice?.ToString("0.00", CultureInfo.InvariantCulture),
            command.SoldOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
}
