namespace Inventory.Api;

internal sealed class RefreshGate : IRefreshGate, IDisposable
{
    private readonly SemaphoreSlim _refresh = new(1, 1);

    public async Task<T> ExclusiveAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(work);
        await _refresh.WaitAsync(cancellationToken);
        try
        {
            return await work(cancellationToken);
        }
        finally
        {
            _refresh.Release();
        }
    }

    public void Dispose()
    {
        _refresh.Dispose();
    }
}
