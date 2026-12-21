using FluentValidation;
using Inventory.Domain.Intake;

namespace Inventory.Application.Intake.RecordEvent;

public sealed class RecordEventCommandValidator : AbstractValidator<RecordEventCommand>
{
    public const int MaxNameLength = 60;

    public RecordEventCommandValidator()
    {
        RuleFor(x => x.IdempotencyKey)
            .NotEmpty()
            .WithName("idempotencyKey")
            .WithMessage("Send an Idempotency-Key header: one unique value per event, the same value on a retry.");

        RuleFor(x => x.IdempotencyKey)
            .MaximumLength(ProcessedEvent.MaxKeyLength)
            .WithName("idempotencyKey")
            .WithMessage($"Idempotency-Key must be at most {ProcessedEvent.MaxKeyLength} characters.");

        RuleFor(x => x.Type)
            .NotNull()
            .WithMessage("Required. One of vehicle_received, vehicle_sold.");

        RuleFor(x => x.Vin)
            .Must(vin => Domain.Vehicles.Vin.Create(vin).IsSuccess)
            .WithMessage($"Required. Exactly {Domain.Vehicles.Vin.Length} characters.");

        When(x => x.Type == InventoryEventType.VehicleReceived, () =>
        {
            RuleFor(x => x.DealershipId).NotNull().WithMessage("Required for vehicle_received.");
            RuleFor(x => x.Make).NotEmpty().WithMessage("Required for vehicle_received.");
            RuleFor(x => x.Make).MaximumLength(MaxNameLength).WithMessage($"Must be at most {MaxNameLength} characters.");
            RuleFor(x => x.Model).NotEmpty().WithMessage("Required for vehicle_received.");
            RuleFor(x => x.Model).MaximumLength(MaxNameLength).WithMessage($"Must be at most {MaxNameLength} characters.");
            RuleFor(x => x.Trim).MaximumLength(MaxNameLength).WithMessage($"Must be at most {MaxNameLength} characters.");
            RuleFor(x => x.Year).NotNull().WithMessage("Required for vehicle_received.");
            RuleFor(x => x.Year).InclusiveBetween(1900, 2100).When(x => x.Year is not null).WithMessage("Must be between 1900 and 2100.");
            RuleFor(x => x.CostPrice).NotNull().WithMessage("Required for vehicle_received.");
            RuleFor(x => x.CostPrice).GreaterThanOrEqualTo(0m).When(x => x.CostPrice is not null).WithMessage("Must be 0 or greater.");
            RuleFor(x => x.ListPrice).NotNull().WithMessage("Required for vehicle_received.");
            RuleFor(x => x.ListPrice).GreaterThanOrEqualTo(0m).When(x => x.ListPrice is not null).WithMessage("Must be 0 or greater.");
        });
    }
}
