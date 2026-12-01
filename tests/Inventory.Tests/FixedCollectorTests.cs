using Inventory.Api;
using Inventory.Tests;

namespace Inventory.Tests;

public sealed class FixedCollectorTests
{
    [Fact]
    public async Task A_non_cancelled_call_is_collectedAsync()
    {
        var expected = new Collected([]);
        var collector = new FixedCollector(expected);
        var result = await collector.CollectAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(expected, result);
        Assert.Equal(1, collector.Calls);
    }

    [Fact]
    public async Task A_cancelled_call_is_not_collectedAsync()
    {
        var collector = new FixedCollector(new Collected([]));
        var cancellation = new CancellationToken(true);
        await Assert.ThrowsAsync<OperationCanceledException>(() => collector.CollectAsync(cancellation).WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(0, collector.Calls);
    }
}
