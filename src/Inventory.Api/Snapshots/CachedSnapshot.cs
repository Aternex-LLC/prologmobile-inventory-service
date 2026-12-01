namespace Inventory.Api;

internal sealed record CachedSnapshot(InventoryResponse Snapshot, long Stamp);
