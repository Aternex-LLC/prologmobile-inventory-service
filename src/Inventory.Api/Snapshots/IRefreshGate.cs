namespace Inventory.Api;

internal interface IRefreshGate
{
    Task<T> ExclusiveAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken);
}
