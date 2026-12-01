using Examples.InlineTests;

namespace Examples.InlineTests.Tests;

public sealed class ShippingFeeTests
{
    [Fact]
    public void Quote_1500_10m_is_5m()
    {
        var subject = new ShippingFee(2.5m);
        Assert.Equal(5m, subject.Quote(1500, 10m));
    }

    [Fact]
    public void Quote_1_100m_is_0m()
    {
        var subject = new ShippingFee(2.5m);
        Assert.Equal(0m, subject.Quote(1, 100m));
    }

    [Fact]
    public void Quote_0_10m_throws_ArgumentOutOfRangeException()
    {
        var subject = new ShippingFee(2.5m);
        Assert.Throws<ArgumentOutOfRangeException>(() => subject.Quote(0, 10m));
    }

    [Fact]
    public void New_ShippingFee_minus_1m_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ShippingFee(-1m));
    }

    [Fact]
    public void Free_shipping_starts_at_the_threshold()
    {
        var fee = new ShippingFee(9m);
        Assert.Equal(9m, fee.Quote(1000, ShippingFee.FreeFrom - 1));
        Assert.Equal(0m, fee.Quote(1000, ShippingFee.FreeFrom));
    }
}
