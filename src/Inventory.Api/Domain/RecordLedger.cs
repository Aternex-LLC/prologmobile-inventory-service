namespace Inventory.Api;

internal sealed class RecordLedger
{
    private readonly List<InventoryItem> _items;
    private readonly Dictionary<int, SourceRecord> _seen;
    private readonly Dictionary<string, string> _categories = new(StringComparer.Ordinal);

    public RecordLedger(int capacity = 0)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(capacity, 25000);
        _items = new List<InventoryItem>(capacity);
        _seen = new Dictionary<int, SourceRecord>(capacity);
    }

    public CollectFailed? Admit(RecordPage page)
    {
        var staged = new RecordPageStage(_seen, _categories);
        return staged.AdmitAll(page) ?? NewRecordsProblem(page, staged.Items.Count) ?? CountProblem(page, staged.Items.Count) ?? Commit(staged);
    }

    private CollectFailed? Commit(RecordPageStage staged)
    {
        var items = staged.Items;
        var seen = staged.Seen;
        _items.AddRange(items);
        foreach (var entry in seen)
        {
            _seen[entry.Key] = entry.Value;
        }

        return null;
    }

    public CollectResult FinishCrawl(int totalRecords, int lastPage)
    {
        var result = Finish(totalRecords, lastPage);
        _seen.Clear();
        return result;
    }

    private static CollectFailed? NewRecordsProblem(RecordPage page, int added) => added > page.PageSize ? new CollectFailed(Problem.PageMismatch, page.Page, 0, 0) : null;

    private CollectFailed? CountProblem(RecordPage page, int added)
    {
        var count = (long)_items.Count + added;
        var remaining = Math.Max(0L, (long)page.TotalPages - page.Page);
        var maximum = count + remaining * page.PageSize;
        return count > page.TotalRecords || maximum < page.TotalRecords ? new CollectFailed(Problem.CountMismatch, page.Page, 0, 0) : null;
    }

    public CollectResult Finish(int totalRecords, int lastPage)
    {
        if (_items.Count != totalRecords)
        {
            return new CollectFailed(Problem.CountMismatch, lastPage, 0, 0);
        }

        return new Collected(new List<InventoryItem>(_items).AsReadOnly());
    }
}
