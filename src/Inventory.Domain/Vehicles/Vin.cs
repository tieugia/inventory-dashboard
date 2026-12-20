using Inventory.SharedKernel;

namespace Inventory.Domain.Vehicles;

public sealed record Vin
{
    public const int Length = 17;

    private Vin(string value) => Value = value;

    public string Value { get; }

    public static Result<Vin> Create(string? raw)
    {
        var normalized = raw?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(normalized) || normalized.Length != Length)
            return Error.Validation("vin", $"VIN must be exactly {Length} characters.");

        return new Vin(normalized);
    }

    public static Vin From(string raw)
    {
        var result = Create(raw);
        if (result.IsFailure)
            throw new ArgumentException(result.Error.Description, nameof(raw));
        return result.Value;
    }

    public override string ToString() => Value;
}
