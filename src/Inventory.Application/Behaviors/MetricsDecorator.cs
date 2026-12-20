using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Abstractions.Observability;

namespace Inventory.Application.Behaviors;

public static class MetricsDecorator
{
    public sealed class CommandHandler<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> innerHandler,
        IInventoryMetrics metrics)
        : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken)
        {
            var result = await innerHandler.HandleAsync(command, cancellationToken);

            if (result.IsFailure && result.Error.Code is "open_action_exists" or "version_mismatch")
                metrics.WriteRejected(result.Error.Code);

            return result;
        }
    }
}
