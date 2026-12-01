using System.Collections.Frozen;

namespace Examples.Statics;

public static class CurrencyTable
{
    private static readonly FrozenDictionary<string, int> Decimals;

    static CurrencyTable()
    {
        Decimals = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["USD"] = 2, ["JPY"] = 0, ["KWD"] = 3 }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    public static int DecimalsFor(string currency) => Decimals.TryGetValue(currency, out var places) ? places : 2;
}
