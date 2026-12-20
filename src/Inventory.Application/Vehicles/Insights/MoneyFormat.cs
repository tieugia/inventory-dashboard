using System.Globalization;

namespace Inventory.Application.Vehicles.Insights;

internal static class MoneyFormat
{
    public static string Whole(decimal value) => value.ToString("#,0", CultureInfo.InvariantCulture);

    public static string Cents(decimal value) => value.ToString("#,0.00", CultureInfo.InvariantCulture);
}
