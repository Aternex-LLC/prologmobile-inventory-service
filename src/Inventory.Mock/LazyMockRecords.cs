using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Inventory.Api;

namespace Inventory.Mock;

internal sealed class LazyMockRecords
{
    private readonly int _count;
    private readonly Func<int, SourceRecord> _createRecord;
    private readonly ConcurrentDictionary<int, SourceRecord> _records = new();

    public LazyMockRecords(int count, Func<int, SourceRecord>? createRecord = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        _count = count;
        _createRecord = createRecord ?? MockCatalog.Record;
    }

    public int Count => _count;

    public SourceRecord this[int index]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _count);
            return _records.GetOrAdd(index, key => _createRecord(key + 1));
        }
    }

    public IEnumerator<SourceRecord> GetEnumerator() => ((IEnumerable<SourceRecord>)Enumerable.Range(0, _count).Select(index => this[index]).ToArray()).GetEnumerator();
}
