namespace Inventory.Api;

internal interface IInventoryAggregator
{
    AggregateResult Summarize(IReadOnlyList<InventoryItem> items);
}
