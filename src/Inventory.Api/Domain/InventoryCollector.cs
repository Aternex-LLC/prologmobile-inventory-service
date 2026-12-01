namespace Inventory.Api;

internal sealed class InventoryCollector : IInventoryCollector
{
    private readonly IRecordPageSource _source;
    private readonly CollectorSettings _settings;

    public InventoryCollector(IRecordPageSource source, CollectorSettings settings)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(settings);
        _source = source;
        _settings = settings;
    }

    public async Task<CollectResult> CollectAsync(CancellationToken cancellationToken)
    {
        var result = await _source.GetPageAsync(1, _settings.PageSize, cancellationToken);
        if (result is CollectFailed failed)
        {
            return failed;
        }

        var first = RequireLoaded(result);
        return await CollectFromFirstAsync(first, cancellationToken);
    }

    private async Task<CollectResult> CollectFromFirstAsync(RecordPage first, CancellationToken cancellationToken)
    {
        var problem = PageRules.FirstPageProblem(first, _settings.PageSize);
        if (problem is Problem failureProblem)
        {
            return new CollectFailed(failureProblem, 1, 0, 0);
        }

        if (first.TotalPages > _settings.MaxPages)
        {
            return new CollectFailed(Problem.TooManyPages, 1, 0, 0);
        }

        return await CollectRestAsync(first, cancellationToken);
    }

    private async Task<CollectResult> CollectRestAsync(RecordPage first, CancellationToken cancellationToken)
    {
        var ledger = new RecordLedger(Math.Min(first.TotalRecords, 25000));
        var failure = ledger.Admit(first);
        if (failure is not null)
        {
            return failure;
        }

        failure = await CollectRemainingAsync(first, ledger, cancellationToken);
        if (failure is not null)
        {
            return failure;
        }

        return ledger.FinishCrawl(first.TotalRecords, first.TotalPages);
    }

    private async Task<CollectFailed?> CollectRemainingAsync(RecordPage first, RecordLedger ledger, CancellationToken cancellationToken)
    {
        var pending = new Queue<(int Number, Task<PageResult> Task)>();
        var next = 2;
        var limit = Math.Clamp(first.TotalRecords - first.Records.Count, 1, Math.Min(8, _settings.ConcurrencyLimit));
        try
        {
            while (next <= first.TotalPages || pending.Count > 0)
            {
                next = FillPending(pending, next, first.TotalPages, limit, cancellationToken);
                var entry = pending.Dequeue();
                var failure = await ReadPageAsync(entry.Number, first, ledger, entry.Task);
                if (failure is not null)
                {
                    return failure;
                }
            }

            return null;
        }
        finally
        {
            await DrainAsync(pending);
        }
    }

    private static async Task DrainAsync(Queue<(int Number, Task<PageResult> Task)> pending)
    {
        await ((Task)Task.WhenAll(pending.Select(entry => entry.Task))).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    private int FillPending(Queue<(int Number, Task<PageResult> Task)> pending, int next, int totalPages, int limit, CancellationToken cancellationToken)
    {
        while (next <= totalPages && pending.Count < limit)
        {
            var task = _source.GetPageAsync(next, _settings.PageSize, cancellationToken);
            pending.Enqueue((next++, task));
            if (task.IsCompleted)
            {
                break;
            }
        }

        return next;
    }

    private static async Task<CollectFailed?> ReadPageAsync(int number, RecordPage first, RecordLedger ledger, Task<PageResult> task)
    {
        var result = await task;
        if (result is CollectFailed failed)
        {
            return failed;
        }

        var page = RequireLoaded(result);
        var problem = PageRules.NextPageProblem(page, first, number);
        if (problem is Problem failureProblem)
        {
            return new CollectFailed(failureProblem, number, 0, 0);
        }

        return ledger.Admit(page);
    }

    private static RecordPage RequireLoaded(PageResult result)
    {
        if (result is not PageLoaded loaded)
        {
            throw new InvalidOperationException("Unknown page result.");
        }

        return loaded.Page;
    }
}
