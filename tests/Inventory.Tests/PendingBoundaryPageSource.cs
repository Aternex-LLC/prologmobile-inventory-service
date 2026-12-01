using Inventory.Api;

namespace Inventory.Tests;

internal sealed class PendingBoundaryPageSource : IRecordPageSource
{
    private readonly int _remaining;
    private readonly TaskCompletionSource<PageResult> _pending = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public PendingBoundaryPageSource(int remaining)
    {
        _remaining = remaining;
    }

    public List<int> Requested { get; } = [];

    public Task<PageResult> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        Requested.Add(page);
        if (page == 1)
        {
            return Task.FromResult<PageResult>(new PageLoaded(Sample.Page(1, 1, 12, _remaining + 1, Sample.Valid(1))));
        }

        return _pending.Task;
    }

    public void FailPending()
    {
        _pending.TrySetResult(new CollectFailed(Problem.UpstreamUnreachable, 2, 0, 0));
    }
}
