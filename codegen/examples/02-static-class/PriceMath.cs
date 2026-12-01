namespace Examples.StaticClasses;

public static class PriceMath
{
    public const int Decimals = 2;

    public static decimal ApplyDiscount(decimal price, decimal percent)
    {
        var rate = 0m;
        if (percent >= 100m)
        {
            rate = 1m;
        }
        else if (percent > 0m)
        {
            rate = percent / 100m;
        }
        else
        {
            rate = 0m;
        }

        return decimal.Round(price * (1m - rate), Decimals, MidpointRounding.ToEven);
    }
}
