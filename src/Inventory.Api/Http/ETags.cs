namespace Inventory.Api.Http;

public static class ETags
{
    public const string IfMatchHeader = "If-Match";

    public static string For(int version) => $"\"{version}\"";

    public static int? ParseIfMatch(string? headerValue)
    {
        if (string.IsNullOrWhiteSpace(headerValue)) return null;
        var trimmed = headerValue.Trim();
        if (trimmed.StartsWith("W/", StringComparison.Ordinal)) trimmed = trimmed[2..];
        trimmed = trimmed.Trim('"');
        return int.TryParse(trimmed, out var parsedVersion) && parsedVersion > 0 ? parsedVersion : -1;
    }
}
