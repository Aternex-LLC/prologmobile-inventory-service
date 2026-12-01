using Inventory.Api;

namespace Inventory.Tests;

internal sealed class WaitingCollector : IInventoryCollector
{
    public async Task<CollectResult> CollectAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
        return new Collected([]);
    }
}
