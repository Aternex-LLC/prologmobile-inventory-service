namespace Inventory.Api;

internal sealed record SourceRecord(int? Id, string? Name, string? Category, decimal? Price, int? Quantity, string? LastUpdated);
