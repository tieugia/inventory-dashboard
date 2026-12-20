namespace Inventory.Infrastructure.Database.Configurations;

internal static class SqlCheckHelpers
{
    public static string InList<T>(IEnumerable<T> values, Func<T, string> format) =>
        string.Join(", ", values.Select(value => $"'{format(value)}'"));
}
