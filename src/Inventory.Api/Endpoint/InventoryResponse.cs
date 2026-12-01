namespace Inventory.Api;

internal sealed record InventoryResponse(IReadOnlyList<CategoryResponse> Categories, IReadOnlyList<ExcludedItemResponse> ExcludedItems);
