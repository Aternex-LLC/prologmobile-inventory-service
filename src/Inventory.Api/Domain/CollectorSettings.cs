namespace Inventory.Api;

internal sealed record CollectorSettings
{
    public CollectorSettings(int PageSize, int MaxPages, int ConcurrencyLimit = 1000)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(ConcurrencyLimit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(ConcurrencyLimit, 10000);
        ArgumentOutOfRangeException.ThrowIfLessThan(PageSize, PageRules.MinPageSize);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(PageSize, PageRules.MaxPageSize);
        ArgumentOutOfRangeException.ThrowIfLessThan(MaxPages, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(MaxPages, 1000000);
        this.PageSize = PageSize;
        this.MaxPages = MaxPages;
        this.ConcurrencyLimit = ConcurrencyLimit;
    }

    public int ConcurrencyLimit { get; }

    public int PageSize { get; }

    public int MaxPages { get; }
}
