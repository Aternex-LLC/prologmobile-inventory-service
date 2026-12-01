namespace Inventory.Api;

internal sealed class SnapshotSource : ISnapshotSource
{
    private readonly ISnapshotReader _reader;
    private readonly ISnapshotCache _cache;
    private readonly IRefreshGate _gate;
    private readonly ISnapshotDeadline _deadline;

    public SnapshotSource(ISnapshotReader reader, ISnapshotCache cache, IRefreshGate gate, ISnapshotDeadline deadline)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(gate);
        ArgumentNullException.ThrowIfNull(deadline);
        _reader = reader;
        _cache = cache;
        _gate = gate;
        _deadline = deadline;
    }

    public async Task<ReadResult> GetAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_cache.TryGet(out var cached))
        {
            return new ReadResult(cached, null);
        }

        return await _deadline.RunAsync(token => _gate.ExclusiveAsync(RefreshAsync, token), cancellationToken);
    }

    private async Task<ReadResult> RefreshAsync(CancellationToken cancellationToken)
    {
        if (_cache.TryGet(out var cached))
        {
            return new ReadResult(cached, null);
        }

        var result = await _reader.ReadAsync(cancellationToken);
        if (result.Snapshot is not null && !cancellationToken.IsCancellationRequested)
        {
            _cache.Store(result.Snapshot);
        }

        return result;
    }
}
