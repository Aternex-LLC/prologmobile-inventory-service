using System.Globalization;

namespace Inventory.Api.Common;

internal static class MoneyExtensions
{
    public const int MaxPlaces = 6;

    private static readonly CultureInfo UnitedStates = CultureInfo.GetCultureInfo("en-US");

    public static decimal AsDecimal(this double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Only finite numbers convert to decimal.");
        }

        return decimal.Parse(value.ToString(CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    public static decimal AsDecimal(this string value) => decimal.Parse(value, NumberStyles.Number, CultureInfo.InvariantCulture);

    public static decimal AsCurrency(this decimal value, int places = 2)
    {
        if (places < 0 || places > MaxPlaces)
        {
            throw new ArgumentOutOfRangeException(nameof(places), "Money keeps 0 to 6 decimal places.");
        }

        return decimal.Parse(Math.Round(value, places, MidpointRounding.AwayFromZero).ToString("F" + places.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture), NumberStyles.Number, CultureInfo.InvariantCulture);
    }

    public static string AsFormattedUsd(this decimal value, int places = 2) => value.AsCurrency(places).ToString("C" + places.ToString(CultureInfo.InvariantCulture), UnitedStates);

    public static int DecimalPlaces(this decimal value) => value.Scale;

    public static int MoneyPlaces(this IEnumerable<decimal> values) => Math.Min(MaxPlaces, values.Aggregate(2, (most, value) => Math.Max(most, (int)value.Scale)));
}
