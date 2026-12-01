using System.Collections.Frozen;

namespace Examples.Contracts;

public sealed class FlatRateTable : IRateTable
{
    private static readonly FrozenSet<string> Regions = new[] { "EU", "US" }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    public decimal RateFor(string region)
    {
        if (!Regions.Contains(region))
        {
            throw new KeyNotFoundException(region);
        }

        return 4m;
    }
}
