namespace Examples.Classes;

public sealed class ShippingQuoteCalculator
{
    public const int FreeShippingThreshold = 100;
    public const int MaxPackageWeightGrams = 30000;

    private readonly decimal _baseRate;
    private readonly decimal _ratePerKilogram;
    private readonly decimal _expressMultiplier;
    private readonly IReadOnlyDictionary<string, decimal> _regionSurcharges;
    private int _quotesIssued;

    public ShippingQuoteCalculator(decimal baseRate, decimal ratePerKilogram, decimal expressMultiplier, IReadOnlyDictionary<string, decimal> regionSurcharges)
    {
        ArgumentNullException.ThrowIfNull(regionSurcharges);
        _baseRate = baseRate;
        _ratePerKilogram = ratePerKilogram;
        _expressMultiplier = expressMultiplier;
        _regionSurcharges = regionSurcharges;
    }

    public decimal BaseRate => _baseRate;

    public int QuotesIssued => _quotesIssued;

    public IReadOnlyCollection<string> SupportedRegions => _regionSurcharges.Keys.ToArray();

    public decimal Quote(int weightGrams, string region, bool express, decimal orderTotal)
    {
        ValidateRequest(weightGrams, region);
        _quotesIssued++;
        if (orderTotal >= FreeShippingThreshold)
        {
            return 0m;
        }

        var cost = _baseRate + CalculateWeightCost(weightGrams) + _regionSurcharges[region];
        return decimal.Round(ApplyExpress(cost, express), 2, MidpointRounding.AwayFromZero);
    }

    private void ValidateRequest(int weightGrams, string region)
    {
        if (weightGrams < 1 || weightGrams > MaxPackageWeightGrams)
        {
            throw new ArgumentOutOfRangeException(nameof(weightGrams));
        }

        if (!_regionSurcharges.ContainsKey(region))
        {
            throw new ArgumentException("Unknown region.", nameof(region));
        }
    }

    private decimal CalculateWeightCost(int weightGrams) => Math.Ceiling(weightGrams / 1000m) * _ratePerKilogram;

    private decimal ApplyExpress(decimal cost, bool express) => express ? cost * _expressMultiplier : cost;
}
