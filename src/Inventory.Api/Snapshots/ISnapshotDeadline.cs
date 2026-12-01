namespace Inventory.Api;

internal interface ISnapshotDeadline
{
    Task<ReadResult> RunAsync(Func<CancellationToken, Task<ReadResult>> read, CancellationToken cancellationToken);
}
