namespace Inventory.Api;

internal static class PageRules
{
    public const int MinPageSize = 1;
    public const int MaxPageSize = 25;

    public static int ExpectedPages(int totalRecords, int pageSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);
        var full = totalRecords / pageSize;
        var remainder = totalRecords % pageSize;
        return remainder == 0 ? full : full + 1;
    }

    public static Problem? FirstPageProblem(RecordPage page, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(page);
        return IsConsistentFirst(page, pageSize) ? null : Problem.PageMismatch;
    }

    public static Problem? NextPageProblem(RecordPage page, RecordPage first, int number)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(first);
        return IsConsistentNext(page, first, number) ? null : Problem.PageMismatch;
    }

    private static bool IsConsistentFirst(RecordPage page, int pageSize) => page.Page == 1 && IsAcceptedSize(page.PageSize, pageSize) && HasPlausibleTotals(page);

    private static bool IsAcceptedSize(int reported, int requested) => reported == requested && requested >= MinPageSize && requested <= MaxPageSize;

    private static bool HasPlausibleTotals(RecordPage page) => page.TotalRecords >= 0 && page.TotalPages >= ExpectedPages(page.TotalRecords, page.PageSize) && (page.TotalRecords > 0 || page.TotalPages <= 1);

    private static bool SameTotals(RecordPage page, RecordPage first) => page.PageSize == first.PageSize && page.TotalPages == first.TotalPages && page.TotalRecords == first.TotalRecords;

    private static bool IsConsistentNext(RecordPage page, RecordPage first, int number) => page.Page == number && SameTotals(page, first);
}
