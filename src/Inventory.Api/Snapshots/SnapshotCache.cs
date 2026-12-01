using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Options;

namespace Inventory.Api;

internal sealed class SnapshotCache : ISnapshotCache
{
    private readonly TimeProvider _time;
    private readonly SnapshotOptions _options;
    private CachedSnapshot? _latest;

    public SnapshotCache(TimeProvider time, IOptions<SnapshotOptions> options)
    {
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(options);
        _time = time;
        _options = options.Value;
    }

    public bool TryGet([NotNullWhen(true)] out InventoryResponse? snapshot)
    {
        var latest = Volatile.Read(ref _latest);
        var fresh = IsFresh(latest);
        snapshot = fresh ? latest!.Snapshot : null;
        return fresh;
    }

    public void Store(InventoryResponse snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Volatile.Write(ref _latest, new CachedSnapshot(snapshot, _time.GetTimestamp()));
    }

    private bool IsFresh(CachedSnapshot? latest) => latest is not null && _time.GetElapsedTime(latest.Stamp) < TimeSpan.FromSeconds(_options.CacheSeconds);
}
