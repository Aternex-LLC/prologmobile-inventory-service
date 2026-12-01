using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventory.Api.Common;

namespace Inventory.Api;

internal sealed class MoneyJsonConverter : JsonConverter<decimal>
{
    public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.GetDecimal();

    public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        var places = new[] { value }.MoneyPlaces();
        writer.WriteRawValue(value.AsCurrency(places).ToString("F" + places.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture));
    }
}
