namespace Inventory.SharedKernel;

public sealed class ValidationErrors
{
    private readonly Dictionary<string, List<string>> _errors = new();

    public void Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var messages))
            _errors[field] = messages = [];
        messages.Add(message);
    }

    public bool Any => _errors.Count > 0;

    public Error ToError() =>
        Error.Validation(_errors.ToDictionary(entry => entry.Key, entry => entry.Value.ToArray()));
}
