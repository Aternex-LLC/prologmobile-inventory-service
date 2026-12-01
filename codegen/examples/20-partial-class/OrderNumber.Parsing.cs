using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Examples.Partials;

public sealed partial class OrderNumber
{
    public static bool TryParse(string? text, [NotNullWhen(true)] out OrderNumber? number)
    {
        number = null;
        if (text is null || !text.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return false;
        }

        number = Parse(text.AsSpan(Prefix.Length));
        return number is not null;
    }

    private static OrderNumber? Parse(ReadOnlySpan<char> digits) => int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value > 0 ? new OrderNumber(value) : null;
}
