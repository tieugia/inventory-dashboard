using FluentValidation;

namespace Inventory.Application.Actions.CreateAction;

public sealed class CreateActionCommandValidator : AbstractValidator<CreateActionCommand>
{
    public const int MaxNoteLength = 1000;

    public CreateActionCommandValidator()
    {
        RuleFor(x => x.Type)
            .NotNull()
            .WithMessage("Required. One of price_reduction, transfer, wholesale, promotion, other.");

        RuleFor(x => x.Note)
            .MaximumLength(MaxNoteLength)
            .WithMessage($"Must be at most {MaxNoteLength} characters.");

        RuleFor(x => x.TargetPrice)
            .GreaterThan(0m)
            .When(x => x.TargetPrice is not null)
            .WithMessage("Must be greater than 0.");

        RuleFor(x => x.TargetPrice)
            .NotNull()
            .When(x => x.Type == ActionType.PriceReduction)
            .WithMessage("Required for a price_reduction.");

        // Without a destination the transfer could be approved but never carried out.
        RuleFor(x => x.TargetDealershipId)
            .NotNull()
            .When(x => x.Type == ActionType.Transfer)
            .WithMessage("Required for a transfer.");

        RuleFor(x => x.TargetDealershipId)
            .Null()
            .When(x => x.Type != ActionType.Transfer)
            .WithMessage("Only allowed for a transfer.");
    }
}
