namespace Examples.Contracts;

public sealed class RegionRateTable : IRateTable
{
    private readonly Dictionary<string, decimal> _rates = new(StringComparer.OrdinalIgnoreCase) { ["EU"] = 2.1m, ["US"] = 3.5m };

    public decimal RateFor(string region) => _rates.TryGetValue(region, out var rate) ? rate : throw new KeyNotFoundException(region);
}
