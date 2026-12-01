using Inventory.Api;
using Microsoft.Extensions.Time.Testing;

namespace Inventory.Tests;

internal sealed class LateReader : ISnapshotReader
{
    private readonly FakeTimeProvider _time;
    private readonly ReadResult _result;

    public LateReader(FakeTimeProvider time, ReadResult result)
    {
        _time = time;
        _result = result;
    }

    public int Calls { get; private set; }

    public Task<ReadResult> ReadAsync(CancellationToken cancellationToken)
    {
        Calls = Calls + 1;
        _time.Advance(TimeSpan.FromSeconds(121));
        return Task.FromResult(_result);
    }
}
