using Microsoft.Extensions.Options;

namespace Inventory.Api;

internal sealed class SnapshotDeadline : ISnapshotDeadline
{
    private readonly TimeProvider _time;
    private readonly SnapshotOptions _options;

    public SnapshotDeadline(TimeProvider time, IOptions<SnapshotOptions> options)
    {
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(options);
        _time = time;
        _options = options.Value;
    }

    public async Task<ReadResult> RunAsync(Func<CancellationToken, Task<ReadResult>> read, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(read);
        using var deadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(_options.SnapshotTimeoutMs), _time);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
        try
        {
            var result = await read(linked.Token);
            cancellationToken.ThrowIfCancellationRequested();
            if (deadline.IsCancellationRequested)
            {
                return Late();
            }

            return result;
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            return Late();
        }
    }

    private static ReadResult Late() => new ReadResult(null, new CollectFailed(Problem.SnapshotTimeout, 0, 0, 0));
}
