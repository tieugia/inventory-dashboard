using FluentValidation;
using FluentValidation.Results;
using Inventory.Application.Abstractions.Messaging;

namespace Inventory.Application.Behaviors;

public static class ValidationDecorator
{
    public sealed class CommandHandler<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> innerHandler,
        IEnumerable<IValidator<TCommand>> validators)
        : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken)
        {
            var failures = await ValidateAsync(command, validators, cancellationToken);
            if (failures.Count > 0)
                return ToValidationError(failures);

            return await innerHandler.HandleAsync(command, cancellationToken);
        }
    }

    public sealed class QueryHandler<TQuery, TResponse>(
        IQueryHandler<TQuery, TResponse> innerHandler,
        IEnumerable<IValidator<TQuery>> validators)
        : IQueryHandler<TQuery, TResponse>
        where TQuery : IQuery<TResponse>
    {
        public async Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken)
        {
            var failures = await ValidateAsync(query, validators, cancellationToken);
            if (failures.Count > 0)
                return ToValidationError(failures);

            return await innerHandler.HandleAsync(query, cancellationToken);
        }
    }

    private static async Task<List<ValidationFailure>> ValidateAsync<TRequest>(
        TRequest request,
        IEnumerable<IValidator<TRequest>> validators,
        CancellationToken cancellationToken)
    {
        var validatorList = validators as IValidator<TRequest>[] ?? validators.ToArray();
        if (validatorList.Length == 0)
            return [];

        var context = new ValidationContext<TRequest>(request);
        var results = await Task.WhenAll(validatorList.Select(v => v.ValidateAsync(context, cancellationToken)));

        return results
            .Where(r => !r.IsValid)
            .SelectMany(r => r.Errors)
            .ToList();
    }

    private static Error ToValidationError(List<ValidationFailure> failures)
    {
        var errors = new ValidationErrors();
        foreach (var failure in failures)
        {
            var field = ToCamelCase(failure.PropertyName);
            errors.Add(field, failure.ErrorMessage);
        }

        return errors.ToError();
    }

    private static string ToCamelCase(string propertyName) =>
        string.IsNullOrEmpty(propertyName)
            ? propertyName
            : char.ToLowerInvariant(propertyName[0]) + propertyName[1..];
}
