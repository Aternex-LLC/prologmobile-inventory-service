namespace Inventory.Api;

internal interface IResponseMapper
{
    InventoryResponse Map(AggregateResult result);
}
