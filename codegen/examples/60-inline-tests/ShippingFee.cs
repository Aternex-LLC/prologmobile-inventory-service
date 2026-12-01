namespace Examples.InlineTests;

public sealed class ShippingFee
{
    public const int FreeFrom = 100;

    private readonly decimal _perKilogram;

    public ShippingFee(decimal perKilogram)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(perKilogram);
        _perKilogram = perKilogram;
    }

    public decimal Quote(int grams, decimal orderTotal)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(grams);
        if (orderTotal >= FreeFrom)
        {
            return 0m;
        }

        return Math.Ceiling(grams / 1000m) * _perKilogram;
    }
}
