namespace Inventory.Api;

internal sealed class RecordPageStage
{
    private readonly IReadOnlyDictionary<int, SourceRecord> _existing;
    private readonly Dictionary<string, string> _categories;
    private readonly Dictionary<int, SourceRecord> _seen = [];
    private readonly List<InventoryItem> _items = [];
    private readonly IReadOnlyList<InventoryItem> _itemView;
    private readonly IReadOnlyDictionary<int, SourceRecord> _seenView;

    public RecordPageStage(IReadOnlyDictionary<int, SourceRecord> existing, Dictionary<string, string>? categories = null)
    {
        ArgumentNullException.ThrowIfNull(existing);
        _existing = existing;
        _categories = categories ?? new Dictionary<string, string>(StringComparer.Ordinal);
        _itemView = _items.AsReadOnly();
        _seenView = new System.Collections.ObjectModel.ReadOnlyDictionary<int, SourceRecord>(_seen);
    }

    public IReadOnlyList<InventoryItem> Items => _itemView;

    public IReadOnlyDictionary<int, SourceRecord> Seen => _seenView;

    public CollectFailed? AdmitAll(RecordPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        foreach (var record in page.Records)
        {
            var failure = AdmitRecord(record, page.Page);
            if (failure is not null)
            {
                return failure;
            }
        }

        return null;
    }

    private CollectFailed? AdmitRecord(SourceRecord record, int page)
    {
        var item = RecordRules.ToItem(record, _categories);
        if (item is null)
        {
            return new CollectFailed(Problem.InvalidRecord, page, IdOf(record), 0);
        }

        var copy = FindCopy(item.Id);
        if (copy is not null)
        {
            return IsExactRepeat(copy, record) ? null : new CollectFailed(Problem.ConflictingRecord, page, item.Id, 0);
        }

        _seen[item.Id] = record;
        _items.Add(item);
        return null;
    }

    private SourceRecord? FindCopy(int id)
    {
        if (_seen.TryGetValue(id, out var copy))
        {
            return copy;
        }

        return _existing.GetValueOrDefault(id);
    }

    private static bool IsExactRepeat(SourceRecord copy, SourceRecord record) => copy == record && RecordRules.SamePriceScale(copy.Price, record.Price);

    private static int IdOf(SourceRecord record) => record.Id ?? 0;
}
