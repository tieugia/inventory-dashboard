using Inventory.Application.Abstractions.Messaging;
using Microsoft.Extensions.Logging;

namespace Inventory.Application.Behaviors;

internal static class LoggingDecorator
{
    internal sealed class CommandHandler<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> innerHandler,
        ILogger<CommandHandler<TCommand, TResponse>> logger)
        : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken)
        {
            var commandName = typeof(TCommand).Name;
            logger.LogInformation("Processing command {Command}", commandName);

            var result = await innerHandler.HandleAsync(command, cancellationToken);

            if (result.IsSuccess)
                logger.LogInformation("Completed command {Command}", commandName);
            else
                logger.LogWarning("Completed command {Command} with error {ErrorCode}", commandName, result.Error.Code);

            return result;
        }
    }

    internal sealed class QueryHandler<TQuery, TResponse>(
        IQueryHandler<TQuery, TResponse> innerHandler,
        ILogger<QueryHandler<TQuery, TResponse>> logger)
        : IQueryHandler<TQuery, TResponse>
        where TQuery : IQuery<TResponse>
    {
        public async Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken)
        {
            var queryName = typeof(TQuery).Name;
            logger.LogInformation("Processing query {Query}", queryName);

            var result = await innerHandler.HandleAsync(query, cancellationToken);

            if (result.IsSuccess)
                logger.LogInformation("Completed query {Query}", queryName);
            else
                logger.LogWarning("Completed query {Query} with error {ErrorCode}", queryName, result.Error.Code);

            return result;
        }
    }
}
