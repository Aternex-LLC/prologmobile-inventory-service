namespace Inventory.Api;

internal sealed record ReadResult(InventoryResponse? Snapshot, CollectFailed? Failure);
