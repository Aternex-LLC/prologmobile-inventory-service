namespace Examples.PrimaryConstructors;

public sealed class DiscountPolicy(decimal threshold, decimal percent)
{
    public decimal Threshold { get; } = threshold;

    public decimal Apply(decimal total) => total >= Threshold ? total * (1m - (percent / 100m)) : total;
}
