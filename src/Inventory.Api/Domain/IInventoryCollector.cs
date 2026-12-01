namespace Inventory.Api;

internal interface IInventoryCollector
{
    Task<CollectResult> CollectAsync(CancellationToken cancellationToken);
}
