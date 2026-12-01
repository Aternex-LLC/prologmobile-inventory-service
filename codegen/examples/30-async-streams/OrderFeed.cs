using System.Runtime.CompilerServices;

namespace Examples.AsyncStreams;

public sealed class OrderFeed
{
    private readonly Func<int, CancellationToken, Task<IReadOnlyList<string>>> _fetchPage;

    public OrderFeed(Func<int, CancellationToken, Task<IReadOnlyList<string>>> fetchPage)
    {
        ArgumentNullException.ThrowIfNull(fetchPage);
        _fetchPage = fetchPage;
    }

    public async IAsyncEnumerable<string> ReadAllAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        for (var page = 1; ; page++)
        {
            var orders = await _fetchPage(page, cancellationToken);
            if (orders.Count == 0)
            {
                yield break;
            }

            foreach (var order in orders)
            {
                yield return order;
            }
        }
    }

    public async Task<int> CountAsync(CancellationToken cancellationToken)
    {
        var count = 0;
        await foreach (var order in ReadAllAsync(cancellationToken))
        {
            count += order.Length > 0 ? 1 : 0;
        }

        return count;
    }
}
