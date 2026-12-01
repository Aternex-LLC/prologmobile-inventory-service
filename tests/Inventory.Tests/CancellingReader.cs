using Inventory.Api;

namespace Inventory.Tests;

internal sealed class CancellingReader : ISnapshotReader
{
    private readonly CancellationTokenSource _caller;
    private readonly ReadResult _result;

    public CancellingReader(CancellationTokenSource caller, ReadResult result)
    {
        _caller = caller;
        _result = result;
    }

    public int Calls { get; private set; }

    public async Task<ReadResult> ReadAsync(CancellationToken cancellationToken)
    {
        Calls = Calls + 1;
        await _caller.CancelAsync();
        return _result;
    }
}
