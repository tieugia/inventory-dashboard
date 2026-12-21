using FluentValidation;

namespace Inventory.Application.Vehicles.GetActionQueue;

public sealed class GetActionQueueQueryValidator : AbstractValidator<GetActionQueueQuery>
{
    public GetActionQueueQueryValidator()
    {
        RuleFor(x => x.Stage)
            .Must(ActionQueueStage.IsAllowed)
            .WithMessage("Must be one of all, needs_action, proposed, approved.");

        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .When(x => x.Page is not null)
            .WithMessage("Must be 1 or greater.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, Paging.MaxPageSize)
            .When(x => x.PageSize is not null)
            .WithMessage($"Must be between 1 and {Paging.MaxPageSize}.");
    }
}
