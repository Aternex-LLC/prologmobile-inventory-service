namespace Examples.Expressions;

public static class OrderMath
{
    public static int[] Merge(int[] first, int[] second) => [.. first, .. second, 0];

    public static (decimal Total, int Count) Summarize(IReadOnlyList<decimal> prices) => (prices.Sum(), prices.Count);

    public static decimal Average(IReadOnlyList<decimal> prices)
    {
        var (total, count) = Summarize(prices);
        return count == 0 ? 0m : total / count;
    }

    public static string[] LastTwo(string[] items) => items[^2..];

    public static string Label(string? name) => name?.Trim() ?? throw new ArgumentNullException(nameof(name));

    public static string Json(string sku, int quantity) => $$"""{"sku":"{{sku}}","quantity":{{quantity}}}""";

    public static IEnumerable<string> ExpensiveSkus(IEnumerable<(string Sku, decimal Price)> items) => from item in items where item.Price > 100m orderby item.Sku select item.Sku;

    public static Func<decimal, decimal> Discount(decimal percent) => price => price * (1m - (percent / 100m));

    public static List<string> Normalize(List<string>? names)
    {
        names ??= [];
        names.RemoveAll(string.IsNullOrWhiteSpace);
        return names;
    }

    public static int? Cheapest(int[] prices)
    {
        int? best = null;
        foreach (var price in prices)
        {
            best = best is null || price < best ? price : best;
        }

        return best;
    }

    public static int? FirstLength(string[]? names) => names?[0].Length;
}
