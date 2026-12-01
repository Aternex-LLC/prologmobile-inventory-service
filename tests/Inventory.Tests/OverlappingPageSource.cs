using Inventory.Api;

namespace Inventory.Tests;

internal sealed class OverlappingPageSource : IRecordPageSource
{
    private readonly TaskCompletionSource<PageResult> _second = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public List<int> Requested { get; } = [];

    public Task<PageResult> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        Requested.Add(page);
        if (page == 2)
        {
            return _second.Task;
        }

        if (page == 3)
        {
            _second.TrySetResult(new PageLoaded(Sample.Page(2, 1, 3, 3, Sample.Valid(2))));
        }

        return Task.FromResult<PageResult>(new PageLoaded(Sample.Page(page, 1, 3, 3, Sample.Valid(page))));
    }
}
