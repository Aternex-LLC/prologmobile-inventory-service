namespace Inventory.Api;

internal sealed record CategoryResponse(string Category, decimal TotalInventoryValue, string TotalInventoryValueDisplay, int AvailableRecordCount, RecordReference MostRecentlyUpdated, IReadOnlyList<ItemResponse> Items);
