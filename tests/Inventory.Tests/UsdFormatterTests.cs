using Inventory.Api;
using Inventory.Api.Common;

namespace Inventory.Tests;

public sealed class UsdFormatterTests
{
    [Fact]
    public void New_UsdFormatter_Display_1800m_is_1_800_00()
    {
        Assert.Equal("$1,800.00", new UsdFormatter().Display(1800m));
    }

    [Fact]
    public void New_UsdFormatter_Display_1799_88m_is_1_799_88()
    {
        Assert.Equal("$1,799.88", new UsdFormatter().Display(1799.88m));
    }

    [Fact]
    public void New_UsdFormatter_Display_0_125m_is_0_125()
    {
        Assert.Equal("$0.125", new UsdFormatter().Display(0.125m));
    }

    [Fact]
    public void New_UsdFormatter_Display_12_345m_is_12_345()
    {
        Assert.Equal("$12.345", new UsdFormatter().Display(12.345m));
    }

    [Fact]
    public void New_UsdFormatter_Display_1_23456789m_is_1_234568()
    {
        Assert.Equal("$1.234568", new UsdFormatter().Display(1.23456789m));
    }

    [Fact]
    public void New_UsdFormatter_Display_0m_is_0_00()
    {
        Assert.Equal("$0.00", new UsdFormatter().Display(0m));
    }

    [Fact]
    public void New_UsdFormatter_Display_1234567_5m_is_1_234_567_50()
    {
        Assert.Equal("$1,234,567.50", new UsdFormatter().Display(1234567.5m));
    }

    [Fact]
    public void New_UsdFormatter_Display_minus_1234_5m_is_1_234_50()
    {
        Assert.Equal("-$1,234.50", new UsdFormatter().Display(-1234.5m));
    }

    [Fact]
    public void New_UsdFormatter_Display_minus_0_005m_is_0_005()
    {
        Assert.Equal("-$0.005", new UsdFormatter().Display(-0.005m));
    }

    [Fact]
    public void New_UsdFormatter_Display_minus_0_0000004m_is_0_000000()
    {
        Assert.Equal("$0.000000", new UsdFormatter().Display(-0.0000004m));
    }
}
