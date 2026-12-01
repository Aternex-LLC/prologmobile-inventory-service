using Inventory.Api;

namespace Inventory.Tests;

internal sealed class FixedCollector : IInventoryCollector
{
    private readonly CollectResult _result;
    private readonly int[] _calls = new int[1];

    public FixedCollector(CollectResult result)
    {
        _result = result;
    }

    public int Calls => Volatile.Read(ref _calls[0]);

    public Task<CollectResult> CollectAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Interlocked.Increment(ref _calls[0]);
        return Task.FromResult(_result);
    }
}
