namespace Inventory.Api;

internal interface ISnapshotReader
{
    Task<ReadResult> ReadAsync(CancellationToken cancellationToken);
}
