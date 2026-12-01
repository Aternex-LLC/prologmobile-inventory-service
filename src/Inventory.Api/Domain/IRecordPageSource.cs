namespace Inventory.Api;

internal interface IRecordPageSource
{
    Task<PageResult> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken);
}
