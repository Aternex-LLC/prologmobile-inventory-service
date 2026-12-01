using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventory.Api;
using Inventory.Api.Common;
using Microsoft.Extensions.Options;

namespace Inventory.Tests;

public sealed class MoneyJsonConverterTests
{
    [Fact]
    public void Money_is_written_with_its_own_places_and_never_fewer_than_two()
    {
        var options = MoneyJson.Options;
        Assert.Equal("1800.00", JsonSerializer.Serialize(1800m, options));
        Assert.Equal("0.125", JsonSerializer.Serialize(0.125m, options));
        Assert.Equal("-12.345", JsonSerializer.Serialize(-12.345m, options));
        Assert.Equal("1.234568", JsonSerializer.Serialize(1.23456789m, options));
        Assert.Equal("2.50", JsonSerializer.Serialize(2.5m, options));
        Assert.Equal("79228162514264337593543950335.00", JsonSerializer.Serialize(decimal.MaxValue, options));
        Assert.Equal(12.5m, JsonSerializer.Deserialize<decimal>("12.5", options));
        Assert.Equal(12.345m, JsonSerializer.Deserialize<decimal>("12.345", options));
        Assert.Equal(3, JsonSerializer.Deserialize<decimal>("4.990", options).DecimalPlaces());
    }

    [Fact]
    public void JsonSerializer_Deserialize_decimal_null_MoneyJson_Options_throws_JsonException()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<decimal>("null", MoneyJson.Options));
    }

    [Fact]
    public void New_MoneyJsonConverter_Write_null_1m_new_JsonSerializerOptions_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new MoneyJsonConverter().Write(null!, 1m, new JsonSerializerOptions()));
    }
}
