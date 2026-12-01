using Inventory.Tests;

namespace Inventory.Tests;

public sealed class WaitingCollectorTests
{
    [Fact]
    public async Task A_waiting_collector_observes_cancellationAsync()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None);
        cancellation.CancelAfter(TimeSpan.FromMilliseconds(50));
        var error = await Record.ExceptionAsync(() => new WaitingCollector().CollectAsync(cancellation.Token).WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.True(error is OperationCanceledException);
    }
}
