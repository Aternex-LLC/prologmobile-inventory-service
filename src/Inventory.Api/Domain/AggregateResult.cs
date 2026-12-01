namespace Inventory.Api;

internal sealed record AggregateResult(IReadOnlyList<CategorySummary> Categories, IReadOnlyList<ExcludedItem> ExcludedItems, int MoneyPlaces);
