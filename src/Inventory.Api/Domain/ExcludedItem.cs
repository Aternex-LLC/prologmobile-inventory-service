namespace Inventory.Api;

internal sealed record ExcludedItem(InventoryItem Item, string Reason);
