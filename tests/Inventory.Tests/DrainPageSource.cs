using Inventory.Api;

namespace Inventory.Tests;

internal sealed class DrainPageSource : IRecordPageSource
{
    private readonly TaskCompletionSource<PageResult> _second = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<PageResult> _third = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool ThirdCompleted => _third.Task.IsCompleted;

    public Task<PageResult> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        if (page == 1)
        {
            return Task.FromResult<PageResult>(new PageLoaded(Sample.Page(1, 1, 3, 3, Sample.Valid(1))));
        }

        return page == 2 ? _second.Task : _third.Task;
    }

    public void FailSecond()
    {
        _second.SetResult(new CollectFailed(Problem.UpstreamUnreachable, 2, 0, 0));
    }

    public void CompleteThird()
    {
        _third.SetResult(new PageLoaded(Sample.Page(3, 1, 3, 3, Sample.Valid(3))));
    }
}
