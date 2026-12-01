using System.Text.RegularExpressions;

namespace Inventory.Tests;

internal static class WireInspection
{
    public static SocketsHttpHandler WalkToPrimary(HttpMessageHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        var current = handler;
        for (; current is DelegatingHandler delegating;)
        {
            current = delegating.InnerHandler ?? throw new InvalidOperationException("The handler chain has no inner handler.");
        }

        return current as SocketsHttpHandler ?? throw new InvalidOperationException($"The handler chain ends in {current.GetType().Name}, not SocketsHttpHandler.");
    }

    public static int CountMoneyFields(string json, int places)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(places, 2);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(places, 6);
        var names = Regex.Count(json, "\"(price|totalInventoryValue)\"[ \t\r\n]*:");
        var fields = Regex.Matches(json, "\"(price|totalInventoryValue)\"[ \t\r\n]*:[ \t\r\n]*(-?[0-9]+(\\.[0-9]+)?)[ \t\r\n]*[,}]");
        return fields.Count == names && fields.All(field => field.Groups[3].Value.Length == places + 1) ? fields.Count : -1;
    }
}
