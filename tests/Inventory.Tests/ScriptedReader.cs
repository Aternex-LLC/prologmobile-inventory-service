using Inventory.Api;

namespace Inventory.Tests;

internal sealed class ScriptedReader : ISnapshotReader
{
    private readonly ReadResult _result;
    private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ScriptedReader(ReadResult result, bool held = false)
    {
        _result = result;
        if (!held)
        {
            _gate.SetResult();
        }
    }

    public int Calls { get; private set; }

    public void Release()
    {
        _gate.SetResult();
    }

    public async Task<ReadResult> ReadAsync(CancellationToken cancellationToken)
    {
        Calls = Calls + 1;
        await _gate.Task.WaitAsync(cancellationToken);
        return _result;
    }
}
