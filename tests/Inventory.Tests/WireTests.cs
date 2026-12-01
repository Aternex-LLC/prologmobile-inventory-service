using Inventory.Api;
using Inventory.Tests;

namespace Inventory.Tests;

public sealed class WireTests
{
    [Fact]
    public void Wire_PrimaryOf_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Wire.PrimaryOf(null!));
    }

    [Fact]
    public void Wire_PrimaryOf_new_BudgetStartHandler_TimeProvider_System_throws_InvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() => Wire.PrimaryOf(new BudgetStartHandler(TimeProvider.System)));
    }

    [Fact]
    public void A_chain_ending_in_another_handler_reports_its_type()
    {
        using var terminal = new HttpClientHandler();
        using var chain = new BudgetStartHandler(TimeProvider.System) { InnerHandler = terminal };
        var error = Assert.Throws<InvalidOperationException>(() => Wire.PrimaryOf(chain));
        Assert.Equal("The handler chain ends in HttpClientHandler, not SocketsHttpHandler.", error.Message);
    }

    [Fact]
    public void A_chain_ending_in_a_sockets_handler_returns_it()
    {
        using var terminal = new SocketsHttpHandler();
        using var chain = new BudgetStartHandler(TimeProvider.System) { InnerHandler = terminal };
        Assert.True(ReferenceEquals(Wire.PrimaryOf(chain), terminal));
    }

    [Fact]
    public void A_sockets_handler_is_its_own_primary()
    {
        using var terminal = new SocketsHttpHandler();
        Assert.True(ReferenceEquals(Wire.PrimaryOf(terminal), terminal));
    }

    [Fact]
    public void Wire_MoneyFieldsWithPlaces_price_1_0_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Wire.MoneyFieldsWithPlaces("{\"price\":1}", 0));
    }

    [Fact]
    public void Wire_MoneyFieldsWithPlaces_price_1_0_1_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Wire.MoneyFieldsWithPlaces("{\"price\":1.0}", 1));
    }

    [Fact]
    public void Wire_MoneyFieldsWithPlaces_price_1_0000000_7_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Wire.MoneyFieldsWithPlaces("{\"price\":1.0000000}", 7));
    }

    [Fact]
    public void Wire_MoneyFieldsWithPlaces_price_1_2_is_minus_1()
    {
        Assert.Equal(-1, Wire.MoneyFieldsWithPlaces("{\"price\":1}", 2));
    }

    [Fact]
    public void Wire_MoneyFieldsWithPlaces_price_1_00_2_is_1()
    {
        Assert.Equal(1, Wire.MoneyFieldsWithPlaces("{\"price\":1.00}", 2));
    }

    [Fact]
    public void Wire_MoneyFieldsWithPlaces_price_1_000_3_is_1()
    {
        Assert.Equal(1, Wire.MoneyFieldsWithPlaces("{\"price\":1.000}", 3));
    }

    [Fact]
    public void Wire_MoneyFieldsWithPlaces_price_1_00000_5_is_1()
    {
        Assert.Equal(1, Wire.MoneyFieldsWithPlaces("{\"price\":1.00000}", 5));
    }

    [Fact]
    public void Wire_MoneyFieldsWithPlaces_price_1_000000_6_is_1()
    {
        Assert.Equal(1, Wire.MoneyFieldsWithPlaces("{\"price\":1.000000}", 6));
    }

    [Fact]
    public void Wire_MoneyFieldsWithPlaces_price_1_00e2_2_is_minus_1()
    {
        Assert.Equal(-1, Wire.MoneyFieldsWithPlaces("{\"price\":1.00e2}", 2));
    }

    [Fact]
    public void Wire_MoneyFieldsWithPlaces_price_1_00_totalInventoryValue_2_00_2_is_2()
    {
        Assert.Equal(2, Wire.MoneyFieldsWithPlaces("{\"price\" : 1.00 , \"totalInventoryValue\" : 2.00 }", 2));
    }

    [Fact]
    public void Wire_MoneyFieldsWithPlaces_price_1_00_totalInventoryValue_2_00_2_is_minus_1()
    {
        Assert.Equal(-1, Wire.MoneyFieldsWithPlaces("{\"price\" : \"1.00\", \"totalInventoryValue\" : 2.00}", 2));
    }

    [Fact]
    public void Wire_MoneyFieldsWithPlaces_price_1_00_totalInventoryValue_2_00_2_is_2_2()
    {
        Assert.Equal(2, Wire.MoneyFieldsWithPlaces("{\"price\":1.00,\"totalInventoryValue\":2.00}", 2));
    }

    [Fact]
    public void Wire_MoneyFieldsWithPlaces_price_1_0_totalInventoryValue_2_00_2_is_minus_1()
    {
        Assert.Equal(-1, Wire.MoneyFieldsWithPlaces("{\"price\":1.0,\"totalInventoryValue\":2.00}", 2));
    }

    [Fact]
    public void Wire_MoneyFieldsWithPlaces_price_1_000_totalInventoryValue_2_00_2_is_minus_1()
    {
        Assert.Equal(-1, Wire.MoneyFieldsWithPlaces("{\"price\":1.000,\"totalInventoryValue\":2.00}", 2));
    }

    [Fact]
    public void Wire_MoneyFieldsWithPlaces_price_1_00_totalInventoryValue_2_00_2_is_minus_1_2()
    {
        Assert.Equal(-1, Wire.MoneyFieldsWithPlaces("{\"price\":\"1.00\",\"totalInventoryValue\":2.00}", 2));
    }
}
