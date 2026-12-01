namespace Inventory.Api;

internal sealed record ItemResponse(int Id, string Name, decimal Price, string PriceDisplay, int Quantity, DateTime LastUpdated);
