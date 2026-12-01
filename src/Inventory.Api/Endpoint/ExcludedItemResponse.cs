namespace Inventory.Api;

internal sealed record ExcludedItemResponse(int Id, string Name, string Category, decimal Price, string PriceDisplay, int Quantity, DateTime LastUpdated, string Reason);
