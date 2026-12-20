using FluentValidation;
using Inventory.Application.Actions.CreateAction;

namespace Inventory.Application.Actions.UpdateActionStatus;

public sealed class UpdateActionStatusCommandValidator : AbstractValidator<UpdateActionStatusCommand>
{
    public UpdateActionStatusCommandValidator()
    {
        When(x => x.ExpectedVersion is not null, () =>
        {
            RuleFor(x => x.Status)
                .NotNull()
                .WithMessage("Required. One of approved, done, cancelled.");

            RuleFor(x => x.Note)
                .MaximumLength(CreateActionCommandValidator.MaxNoteLength)
                .WithMessage($"Must be at most {CreateActionCommandValidator.MaxNoteLength} characters.");
        });
    }
}
