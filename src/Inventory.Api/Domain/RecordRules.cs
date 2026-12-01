using System.Globalization;

namespace Inventory.Api;

internal static class RecordRules
{
    private static readonly string[] Formats = ["yyyy-MM-dd'T'HH:mm:ss'Z'", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", "yyyy-MM-dd'T'HH:mm:ss'+00:00'", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'+00:00'"];

    public static InventoryItem? ToItem(SourceRecord? record, Dictionary<string, string>? categories = null)
    {
        if (record is not { Id: int id, Price: decimal price, Quantity: int quantity })
        {
            return null;
        }

        if (id < 1)
        {
            return null;
        }

        return Map(record, id, price, quantity, categories);
    }

    internal static bool SamePriceScale(decimal? left, decimal? right) => left.GetValueOrDefault().Scale == right.GetValueOrDefault().Scale;

    private static InventoryItem? Map(SourceRecord record, int id, decimal price, int quantity, Dictionary<string, string>? categories)
    {
        var name = NormalizeText(record.Name);
        var category = NormalizeCategory(record.Category, categories);
        if (name is null || category is null)
        {
            return null;
        }

        if (!TryReadUtc(record.LastUpdated, out var moment))
        {
            return null;
        }

        return new InventoryItem(id, name, category, price, quantity, moment);
    }

    private static string? NormalizeText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var trimmed = text.AsSpan().Trim();
        return string.Create(trimmed.Length, trimmed, static (destination, source) => source.ToUpperInvariant(destination));
    }

    private static string? NormalizeCategory(string? text, Dictionary<string, string>? categories)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (categories is null)
        {
            return NormalizeText(text);
        }

        if (categories.TryGetValue(text, out var cached))
        {
            return cached;
        }

        var normalized = NormalizeText(text)!;
        categories.Add(text, normalized);
        return normalized;
    }

    private static bool TryReadUtc(string? text, out DateTimeOffset moment)
    {
        moment = default;
        if (text is null)
        {
            return false;
        }

        if (text.Contains(".Z", StringComparison.Ordinal) || text.Contains(".+00:00", StringComparison.Ordinal))
        {
            return false;
        }

        return DateTimeOffset.TryParseExact(text, Formats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out moment);
    }
}
