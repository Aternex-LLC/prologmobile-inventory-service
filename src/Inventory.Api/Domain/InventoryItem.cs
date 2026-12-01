namespace Inventory.Api;

internal sealed record InventoryItem(int Id, string Name, string Category, decimal Price, int Quantity, DateTimeOffset LastUpdated);
