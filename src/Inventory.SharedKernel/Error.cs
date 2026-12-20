namespace Inventory.SharedKernel;

public sealed record Error(
    string Code,
    string Description,
    ErrorType Type,
    IReadOnlyDictionary<string, string[]>? FieldErrors = null,
    IReadOnlyDictionary<string, object?>? Details = null)
{
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.Validation);
    public static readonly Error NullValue = new("general.null", "Null value was provided.", ErrorType.Validation);

    public static Error NotFound(string code, string description) =>
        new(code, description, ErrorType.NotFound);

    public static Error Validation(string field, string message) =>
        new("validation_failed", "One or more fields are invalid.", ErrorType.Validation,
            FieldErrors: new Dictionary<string, string[]> { [field] = [message] });

    public static Error Validation(IReadOnlyDictionary<string, string[]> errors) =>
        new("validation_failed", "One or more fields are invalid.", ErrorType.Validation, FieldErrors: errors);

    public static Error Conflict(string code, string description, IReadOnlyDictionary<string, object?>? details = null) =>
        new(code, description, ErrorType.Conflict, Details: details);

    public static Error BusinessRule(string code, string description, IReadOnlyDictionary<string, object?>? details = null) =>
        new(code, description, ErrorType.BusinessRule, Details: details);

    public static Error PreconditionFailed(string code, string description, IReadOnlyDictionary<string, object?>? details = null) =>
        new(code, description, ErrorType.PreconditionFailed, Details: details);

    public static Error PreconditionRequired(string code, string description) =>
        new(code, description, ErrorType.PreconditionRequired);
}
