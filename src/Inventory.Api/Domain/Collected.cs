namespace Inventory.Api;

internal sealed record Collected(IReadOnlyList<InventoryItem> Items) : CollectResult;
