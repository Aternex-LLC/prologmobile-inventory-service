using System.Globalization;
using Inventory.Api.Common;

namespace Inventory.Tests;

public sealed class MoneyExtensionsTests
{
    [Fact]
    public void Example_0_1d_AsDecimal_is_0_1m()
    {
        Assert.Equal(0.1m, 0.1d.AsDecimal());
    }

    [Fact]
    public void Example_2_675d_AsDecimal_is_2_675m()
    {
        Assert.Equal(2.675m, 2.675d.AsDecimal());
    }

    [Fact]
    public void Minus_17151_51d_AsDecimal_is_minus_17151_51m()
    {
        Assert.Equal(-17151.51m, (-17151.51d).AsDecimal());
    }

    [Fact]
    public void Example_1234_5_AsDecimal_is_1234_5m()
    {
        Assert.Equal(1234.5m, "1234.5".AsDecimal());
    }

    [Fact]
    public void Minus_0_125_AsDecimal_is_minus_0_125m()
    {
        Assert.Equal(-0.125m, "-0.125".AsDecimal());
    }

    [Fact]
    public void Example_1_234_56_AsDecimal_is_1234_56m()
    {
        Assert.Equal(1234.56m, "1,234.56".AsDecimal());
    }

    [Fact]
    public void Double_NaN_AsDecimal_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => double.NaN.AsDecimal());
    }

    [Fact]
    public void Double_PositiveInfinity_AsDecimal_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => double.PositiveInfinity.AsDecimal());
    }

    [Fact]
    public void Double_NegativeInfinity_AsDecimal_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => double.NegativeInfinity.AsDecimal());
    }

    [Fact]
    public void String_null_AsDecimal_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((string)null!).AsDecimal());
    }

    [Fact]
    public void Example_12_34x_AsDecimal_throws_FormatException()
    {
        Assert.Throws<FormatException>(() => "12,34x".AsDecimal());
    }

    [Fact]
    public void Example_1_005m_AsCurrency_is_1_01m()
    {
        Assert.Equal(1.01m, 1.005m.AsCurrency());
    }

    [Fact]
    public void Example_0_125m_AsCurrency_is_0_13m()
    {
        Assert.Equal(0.13m, 0.125m.AsCurrency());
    }

    [Fact]
    public void Example_1_004m_AsCurrency_is_1_00m()
    {
        Assert.Equal(1.00m, 1.004m.AsCurrency());
    }

    [Fact]
    public void Minus_1_005m_AsCurrency_is_minus_1_01m()
    {
        Assert.Equal(-1.01m, (-1.005m).AsCurrency());
    }

    [Fact]
    public void Minus_0_125m_AsCurrency_is_minus_0_13m()
    {
        Assert.Equal(-0.13m, (-0.125m).AsCurrency());
    }

    [Fact]
    public void Minus_1_004m_AsCurrency_is_minus_1_00m()
    {
        Assert.Equal(-1.00m, (-1.004m).AsCurrency());
    }

    [Fact]
    public void Example_0m_AsCurrency_is_0m()
    {
        Assert.Equal(0m, 0m.AsCurrency());
    }

    [Fact]
    public void Minus_0_004m_AsCurrency_ToString_CultureInfo_InvariantCulture_is_0_00()
    {
        Assert.Equal("0.00", (-0.004m).AsCurrency().ToString(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Decimal_MaxValue_AsCurrency_is_decimal_MaxValue()
    {
        Assert.Equal(decimal.MaxValue, decimal.MaxValue.AsCurrency());
    }

    [Fact]
    public void Example_85103_84m_AsFormattedUsd_is_85_103_84()
    {
        Assert.Equal("$85,103.84", 85103.84m.AsFormattedUsd());
    }

    [Fact]
    public void Example_0m_AsFormattedUsd_is_0_00()
    {
        Assert.Equal("$0.00", 0m.AsFormattedUsd());
    }

    [Fact]
    public void Minus_0_004m_AsFormattedUsd_is_0_00()
    {
        Assert.Equal("$0.00", (-0.004m).AsFormattedUsd());
    }

    [Fact]
    public void Example_0_005m_AsFormattedUsd_is_0_01()
    {
        Assert.Equal("$0.01", 0.005m.AsFormattedUsd());
    }

    [Fact]
    public void Minus_0_005m_AsFormattedUsd_is_0_01()
    {
        Assert.Equal("-$0.01", (-0.005m).AsFormattedUsd());
    }

    [Fact]
    public void Minus_1234_5m_AsFormattedUsd_is_1_234_50()
    {
        Assert.Equal("-$1,234.50", (-1234.5m).AsFormattedUsd());
    }

    [Fact]
    public void Example_1234567_891m_AsFormattedUsd_is_1_234_567_89()
    {
        Assert.Equal("$1,234,567.89", 1234567.891m.AsFormattedUsd());
    }

    [Fact]
    public void Example_12_345m_AsCurrency_3_is_12_345m()
    {
        Assert.Equal(12.345m, 12.345m.AsCurrency(3));
    }

    [Fact]
    public void Example_1_0005m_AsCurrency_3_is_1_001m()
    {
        Assert.Equal(1.001m, 1.0005m.AsCurrency(3));
    }

    [Fact]
    public void Minus_1_0005m_AsCurrency_3_is_minus_1_001m()
    {
        Assert.Equal(-1.001m, (-1.0005m).AsCurrency(3));
    }

    [Fact]
    public void Example_1_0004m_AsCurrency_3_is_1_000m()
    {
        Assert.Equal(1.000m, 1.0004m.AsCurrency(3));
    }

    [Fact]
    public void Example_2_5m_AsCurrency_3_ToString_CultureInfo_InvariantCulture_is_2_500()
    {
        Assert.Equal("2.500", 2.5m.AsCurrency(3).ToString(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Example_7m_AsCurrency_ToString_CultureInfo_InvariantCulture_is_7_00()
    {
        Assert.Equal("7.00", 7m.AsCurrency().ToString(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Example_2_5m_AsCurrency_0_ToString_CultureInfo_InvariantCulture_is_3()
    {
        Assert.Equal("3", 2.5m.AsCurrency(0).ToString(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Example_1_5m_AsCurrency_0_is_2m()
    {
        Assert.Equal(2m, 1.5m.AsCurrency(0));
    }

    [Fact]
    public void Example_1m_AsCurrency_minus_1_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => 1m.AsCurrency(-1));
    }

    [Fact]
    public void Example_1m_AsCurrency_7_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => 1m.AsCurrency(7));
    }

    [Fact]
    public void Example_1m_AsCurrency_6_is_1m()
    {
        Assert.Equal(1m, 1m.AsCurrency(6));
    }

    [Fact]
    public void Example_12_345m_AsFormattedUsd_3_is_12_345()
    {
        Assert.Equal("$12.345", 12.345m.AsFormattedUsd(3));
    }

    [Fact]
    public void Minus_0_0005m_AsFormattedUsd_3_is_0_001()
    {
        Assert.Equal("-$0.001", (-0.0005m).AsFormattedUsd(3));
    }

    [Fact]
    public void Example_1234_5m_AsFormattedUsd_3_is_1_234_500()
    {
        Assert.Equal("$1,234.500", 1234.5m.AsFormattedUsd(3));
    }

    [Fact]
    public void Example_4_990_AsDecimal_DecimalPlaces_is_3()
    {
        Assert.Equal(3, "4.990".AsDecimal().DecimalPlaces());
    }

    [Fact]
    public void Example_4_99m_DecimalPlaces_is_2()
    {
        Assert.Equal(2, 4.99m.DecimalPlaces());
    }

    [Fact]
    public void Example_5m_DecimalPlaces_is_0()
    {
        Assert.Equal(0, 5m.DecimalPlaces());
    }

    [Fact]
    public void New_4_99m_12_345m_MoneyPlaces_is_3()
    {
        Assert.Equal(3, new[] { 4.99m, 12.345m }.MoneyPlaces());
    }

    [Fact]
    public void New_4_99m_5m_MoneyPlaces_is_2()
    {
        Assert.Equal(2, new[] { 4.99m, 5m }.MoneyPlaces());
    }

    [Fact]
    public void Array_Empty_decimal_MoneyPlaces_is_2()
    {
        Assert.Equal(2, Array.Empty<decimal>().MoneyPlaces());
    }

    [Fact]
    public void New_0_00000001m_MoneyPlaces_is_6()
    {
        Assert.Equal(6, new[] { 0.00000001m }.MoneyPlaces());
    }

    [Fact]
    public void IEnumerable_decimal_null_MoneyPlaces_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((IEnumerable<decimal>)null!).MoneyPlaces());
    }

    [Fact]
    public void New_1_25m_MoneyPlaces_is_2()
    {
        Assert.Equal(2, new[] { 1.25m }.MoneyPlaces());
    }

    [Fact]
    public void New_0_00001m_MoneyPlaces_is_5()
    {
        Assert.Equal(5, new[] { 0.00001m }.MoneyPlaces());
    }

    [Fact]
    public void New_0_000001m_MoneyPlaces_is_6()
    {
        Assert.Equal(6, new[] { 0.000001m }.MoneyPlaces());
    }

    [Fact]
    public void New_0_0000001m_MoneyPlaces_is_6()
    {
        Assert.Equal(6, new[] { 0.0000001m }.MoneyPlaces());
    }

    [Fact]
    public void Example_0_0000005m_AsCurrency_6_is_0_000001m()
    {
        Assert.Equal(0.000001m, 0.0000005m.AsCurrency(6));
    }

    [Fact]
    public void Example_1m_AsCurrency_6_ToString_CultureInfo_InvariantCulture_is_1_000000()
    {
        Assert.Equal("1.000000", 1m.AsCurrency(6).ToString(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void AsCurrency_value_too_large_for_the_places_keeps_the_most_places_it_can()
    {
        Assert.Equal("79228162514264337593543950335", decimal.MaxValue.AsCurrency().ToString(CultureInfo.InvariantCulture));
        Assert.Equal("792281625142643375935439503.00", 792281625142643375935439503m.AsCurrency().ToString(CultureInfo.InvariantCulture));
        Assert.Equal("792281625142643375935439503.35", 792281625142643375935439503.35m.AsCurrency().ToString(CultureInfo.InvariantCulture));
        Assert.Equal("792281625142643375935439504.0", 792281625142643375935439504m.AsCurrency().ToString(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Example_7_922816251426433e28_AsDecimal_is_79228162514264330000000000000m()
    {
        Assert.Equal(79228162514264330000000000000m, 7.922816251426433e28.AsDecimal());
    }

    [Fact]
    public void Example_7_922816251426434e28_AsDecimal_throws_OverflowException()
    {
        Assert.Throws<OverflowException>(() => 7.922816251426434e28.AsDecimal());
    }

    [Fact]
    public void Minus_7_922816251426433e28_AsDecimal_is_minus_79228162514264330000000000000m()
    {
        Assert.Equal(-79228162514264330000000000000m, (-7.922816251426433e28).AsDecimal());
    }

    [Fact]
    public void Minus_7_922816251426434e28_AsDecimal_throws_OverflowException()
    {
        Assert.Throws<OverflowException>(() => (-7.922816251426434e28).AsDecimal());
    }

    [Fact]
    public void Example_79228162514264337593543950335_AsDecimal_is_decimal_MaxValue()
    {
        Assert.Equal(decimal.MaxValue, "79228162514264337593543950335".AsDecimal());
    }

    [Fact]
    public void Example_79228162514264337593543950336_AsDecimal_throws_OverflowException()
    {
        Assert.Throws<OverflowException>(() => "79228162514264337593543950336".AsDecimal());
    }

    [Fact]
    public void Minus_79228162514264337593543950335_AsDecimal_is_decimal_MinValue()
    {
        Assert.Equal(decimal.MinValue, "-79228162514264337593543950335".AsDecimal());
    }

    [Fact]
    public void Minus_79228162514264337593543950336_AsDecimal_throws_OverflowException()
    {
        Assert.Throws<OverflowException>(() => "-79228162514264337593543950336".AsDecimal());
    }

    [Fact]
    public void IEnumerable_decimal_null_MoneyPlaces_throws_ArgumentNullException_2()
    {
        Assert.Throws<ArgumentNullException>(() => ((IEnumerable<decimal>)null!).MoneyPlaces());
    }
}
