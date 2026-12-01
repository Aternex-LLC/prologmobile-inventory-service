using System.Text.Json;
using Inventory.Api;
using Microsoft.Extensions.Options;

namespace Inventory.Tests;

internal static class MoneyJson
{
    public static readonly JsonSerializerOptions Options = new() { Converters = { new MoneyJsonConverter() } };
}
