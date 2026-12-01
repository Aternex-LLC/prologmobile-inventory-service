namespace Examples.Records;

public sealed record InventoryLine(string Sku, decimal UnitPrice, int Quantity)
{
    public decimal Total => UnitPrice * Quantity;

    public bool IsInStock() => Quantity > 0;
}
