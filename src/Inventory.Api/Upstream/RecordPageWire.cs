namespace Inventory.Api;

internal sealed record RecordPageWire(int Page, int PageSize, int TotalPages, int TotalRecords, IReadOnlyList<SourceRecord?>? Records)
{
    public PageResult ToResult()
    {
        if (Records is null)
        {
            return new CollectFailed(Problem.BadBody, Page, 0, 0);
        }

        if (Records.Any(record => record is null))
        {
            return new CollectFailed(Problem.InvalidRecord, Page, 0, 0);
        }

        return new PageLoaded(new RecordPage(Page, PageSize, TotalPages, TotalRecords, Records.Select(record => record!).ToArray()));
    }
}
