using Inventory.Application.Actions.CreateAction;
using Inventory.Application.Actions.UpdateActionStatus;

namespace Inventory.UnitTests.Application.Actions;

public class ActionValidatorTests
{
    private readonly CreateActionCommandValidator _createValidator = new();
    private readonly UpdateActionStatusCommandValidator _updateValidator = new();

    [Fact]
    public void CreateAction_valid_command_passes()
    {
        var result = _createValidator.Validate(new CreateActionCommand(1, ActionType.PriceReduction, "Drop 5%", 30_000m, null));
        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateAction_requires_type_and_targetPrice_for_price_reduction()
    {
        var missingType = _createValidator.Validate(new CreateActionCommand(1, null, null, null, null));
        Assert.Contains(missingType.Errors, error => error.PropertyName == nameof(CreateActionCommand.Type));

        var missingPrice = _createValidator.Validate(new CreateActionCommand(1, ActionType.PriceReduction, null, null, null));
        Assert.Contains(missingPrice.Errors, error => error.PropertyName == nameof(CreateActionCommand.TargetPrice));
    }

    [Fact]
    public void CreateAction_requires_a_target_dealership_for_a_transfer()
    {
        var missingTarget = _createValidator.Validate(new CreateActionCommand(1, ActionType.Transfer, null, null, null));
        Assert.Contains(missingTarget.Errors, error => error.PropertyName == nameof(CreateActionCommand.TargetDealershipId));

        Assert.True(_createValidator.Validate(new CreateActionCommand(1, ActionType.Transfer, null, null, 2)).IsValid);
    }

    [Fact]
    public void CreateAction_rejects_targetDealership_for_non_transfer_and_overlong_note()
    {
        var result = _createValidator.Validate(new CreateActionCommand(
            1, ActionType.Wholesale, new string('a', CreateActionCommandValidator.MaxNoteLength + 1), -5m, 2));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateActionCommand.Note));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateActionCommand.TargetPrice));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateActionCommand.TargetDealershipId));
    }

    [Fact]
    public void UpdateActionStatus_requires_status_when_version_is_provided()
    {
        var result = _updateValidator.Validate(new UpdateActionStatusCommand(1, null, null, ExpectedVersion: 1));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(UpdateActionStatusCommand.Status));
    }
}
