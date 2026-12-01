namespace Inventory.Api;

internal sealed record CategorySummary(string Category, decimal TotalInventoryValue, int AvailableRecordCount, InventoryItem MostRecentlyUpdated, IReadOnlyList<InventoryItem> Items);
