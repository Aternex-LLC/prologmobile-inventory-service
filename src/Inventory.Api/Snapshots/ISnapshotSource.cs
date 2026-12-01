namespace Inventory.Api;

internal interface ISnapshotSource
{
    Task<ReadResult> GetAsync(CancellationToken cancellationToken);
}
