using Inventory.Api.Common;

namespace Inventory.Api;

internal sealed class InventoryAggregator : IInventoryAggregator
{
    private const string Discontinued = "DISCONTINUED";

    public AggregateResult Summarize(IReadOnlyList<InventoryItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var included = new List<InventoryItem>();
        var excluded = new List<ExcludedItem>();
        foreach (var item in items)
        {
            Partition(item, included, excluded);
        }

        var groups = included.GroupBy(item => item.Category, StringComparer.Ordinal);
        var orderedGroups = groups.OrderBy(group => group.Key, StringComparer.Ordinal);
        var categories = orderedGroups.Select(group => SummarizeCategory(group.Key, group)).ToList();
        return new AggregateResult(categories.AsReadOnly(), OrderById(excluded, entry => entry.Item.Id).AsReadOnly(), CalculateMoneyPlaces(items));
    }

    private static int CalculateMoneyPlaces(IReadOnlyList<InventoryItem> items) => items.Select(item => item.Price).MoneyPlaces();

    private static void Partition(InventoryItem item, List<InventoryItem> included, List<ExcludedItem> excluded)
    {
        var reason = ReasonFor(item);
        if (reason is null)
        {
            included.Add(item);
        }
        else
        {
            excluded.Add(new ExcludedItem(item, reason));
        }
    }

    internal static string? ReasonFor(InventoryItem item) => CategoryReason((item ?? throw new ArgumentNullException(nameof(item))).Category) ?? AmountReason(item.Quantity, "Quantity") ?? AmountReason(item.Price, "Price");

    private static string? CategoryReason(string category) => category == Discontinued ? "Category is discontinued" : null;

    private static string? AmountReason(decimal amount, string name)
    {
        if (amount < 0m)
        {
            return $"{name} is negative";
        }

        if (amount == 0m)
        {
            return $"{name} is zero";
        }

        return null;
    }

    private static List<T> OrderById<T>(IEnumerable<T> items, Func<T, int> id) => items.OrderBy(id).ToList();

    private static CategorySummary SummarizeCategory(string category, IEnumerable<InventoryItem> items)
    {
        var ordered = OrderById(items, item => item.Id);
        var newest = ordered[0];
        foreach (var item in ordered)
        {
            if (item.LastUpdated > newest.LastUpdated)
            {
                newest = item;
            }
        }

        return new CategorySummary(category, ordered.Sum(item => item.Price * item.Quantity), ordered.Count, newest, ordered.AsReadOnly());
    }
}
