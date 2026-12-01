namespace Inventory.Api;

internal sealed record RecordPage
{
    public RecordPage(int Page, int PageSize, int TotalPages, int TotalRecords, IReadOnlyList<SourceRecord> Records)
    {
        if (Records.Any(record => record is null))
        {
            throw new ArgumentException("Records cannot contain null.", nameof(Records));
        }

        this.Page = Page;
        this.PageSize = PageSize;
        this.TotalPages = TotalPages;
        this.TotalRecords = TotalRecords;
        this.Records = Array.AsReadOnly(Records.ToArray());
    }

    public int Page { get; }

    public int PageSize { get; }

    public int TotalPages { get; }

    public int TotalRecords { get; }

    public IReadOnlyList<SourceRecord> Records { get; }
}
