using Inventory.Api;

namespace Inventory.Tests;

internal sealed class EmptySnapshotSource(bool returnNull = false) : ISnapshotSource
{
    public Task<ReadResult> GetAsync(CancellationToken cancellationToken) => Task.FromResult(returnNull ? null! : new ReadResult(null, null));
}
