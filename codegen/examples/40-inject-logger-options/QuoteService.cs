using Examples.Classes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Examples.Services;

public sealed partial class QuoteService
{
    private readonly ShippingQuoteCalculator _calculator;
    private readonly ILogger<QuoteService> _logger;
    private readonly QuoteOptions _options;

    public QuoteService(ShippingQuoteCalculator calculator, ILogger<QuoteService> logger, IOptions<QuoteOptions> options)
    {
        ArgumentNullException.ThrowIfNull(calculator);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(options);
        _calculator = calculator;
        _logger = logger;
        _options = options.Value;
    }

    public decimal Quote(string region, int weightGrams, decimal orderTotal)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(region);
        ArgumentOutOfRangeException.ThrowIfLessThan(weightGrams, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(weightGrams, ShippingQuoteCalculator.MaxPackageWeightGrams);
        ArgumentOutOfRangeException.ThrowIfNegative(orderTotal);
        var quote = _calculator.Quote(weightGrams, region, _options.Express, orderTotal);
        LogQuoted(quote, region);
        return quote;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Quoted {Quote} for {Region}")]
    private partial void LogQuoted(decimal quote, string region);
}
