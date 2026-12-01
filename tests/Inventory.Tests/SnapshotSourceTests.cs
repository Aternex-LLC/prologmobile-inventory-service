using Inventory.Api;
using Microsoft.Extensions.Time.Testing;

namespace Inventory.Tests;

public sealed class SnapshotSourceTests
{
    [Fact]
    public async Task A_snapshot_that_arrives_after_the_deadline_is_not_storedAsync()
    {
        var time = new FakeTimeProvider();
        var reader = new LateReader(time, new ReadResult(new InventoryResponse([], []), null));
        using var gate = new RefreshGate();
        var source = SnapshotChecks.Source(reader, time, 3600, gate);
        Assert.Equal(new ReadResult(null, new CollectFailed(Problem.SnapshotTimeout, 0, 0, 0)), (await source.GetAsync(CancellationToken.None)));
        await source.GetAsync(CancellationToken.None);
        Assert.Equal(2, reader.Calls);
    }

    [Fact]
    public async Task A_cached_snapshot_is_returned_without_readingAsync()
    {
        var reader = new ScriptedReader(new ReadResult(new InventoryResponse([], []), null));
        using var gate = new RefreshGate();
        var source = SnapshotChecks.Source(reader, new FakeTimeProvider(), 60, gate);
        var first = await source.GetAsync(CancellationToken.None);
        var second = await source.GetAsync(CancellationToken.None);
        Assert.Equal(1, reader.Calls);
        Assert.True(ReferenceEquals(first.Snapshot, second.Snapshot));
    }

    [Fact]
    public async Task A_cached_snapshot_is_served_while_another_refresh_holds_the_gateAsync()
    {
        var reader = new ScriptedReader(new ReadResult(new InventoryResponse([], []), null));
        using var gate = new RefreshGate();
        var source = SnapshotChecks.Source(reader, new FakeTimeProvider(), 60, gate);
        await source.GetAsync(CancellationToken.None);
        var held = new TaskCompletionSource<int>();
        var holder = gate.ExclusiveAsync(_ => held.Task, CancellationToken.None);
        var served = await source.GetAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(served.Snapshot is not null);
        held.SetResult(0);
        await holder;
    }

    [Fact]
    public async Task A_failure_is_returned_and_not_storedAsync()
    {
        var reader = new ScriptedReader(new ReadResult(null, new CollectFailed(Problem.BadBody, 1, 0, 200)));
        using var gate = new RefreshGate();
        var source = SnapshotChecks.Source(reader, new FakeTimeProvider(), 60, gate);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), (await source.GetAsync(CancellationToken.None)).Failure);
        await source.GetAsync(CancellationToken.None);
        Assert.Equal(2, reader.Calls);
    }

    [Fact]
    public async Task A_snapshot_is_read_again_once_the_cache_window_endsAsync()
    {
        var time = new FakeTimeProvider();
        var reader = new ScriptedReader(new ReadResult(new InventoryResponse([], []), null));
        using var gate = new RefreshGate();
        var source = SnapshotChecks.Source(reader, time, 60, gate);
        await source.GetAsync(CancellationToken.None);
        time.Advance(TimeSpan.FromSeconds(60));
        await source.GetAsync(CancellationToken.None);
        Assert.Equal(2, reader.Calls);
    }

    [Fact]
    public async Task Concurrent_cache_misses_share_one_readAsync()
    {
        var reader = new ScriptedReader(new ReadResult(new InventoryResponse([], []), null), held: true);
        using var gate = new RefreshGate();
        var source = SnapshotChecks.Source(reader, new FakeTimeProvider(), 60, gate);
        var first = source.GetAsync(CancellationToken.None);
        var second = source.GetAsync(CancellationToken.None);
        reader.Release();
        var answers = await Task.WhenAll(first, second);
        Assert.Equal(1, reader.Calls);
        Assert.True(ReferenceEquals(answers[0].Snapshot, answers[1].Snapshot));
    }

    [Fact]
    public async Task A_caller_waiting_behind_another_read_is_refused_at_the_deadlineAsync()
    {
        var time = new FakeTimeProvider();
        var reader = new ScriptedReader(new ReadResult(new InventoryResponse([], []), null), held: true);
        using var gate = new RefreshGate();
        var source = new SnapshotSource(reader, SnapshotChecks.Cache(time, 60), gate, SnapshotChecks.Deadline(time, 1000));
        var first = source.GetAsync(CancellationToken.None);
        var second = source.GetAsync(CancellationToken.None);
        Assert.False(second.IsCompleted);
        time.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal(new ReadResult(null, new CollectFailed(Problem.SnapshotTimeout, 0, 0, 0)), await second);
        Assert.Equal(new ReadResult(null, new CollectFailed(Problem.SnapshotTimeout, 0, 0, 0)), await first);
    }

    [Fact]
    public async Task A_caller_cancelled_during_a_successful_read_gets_cancellation_and_nothing_is_cachedAsync()
    {
        using var caller = new CancellationTokenSource();
        var reader = new CancellingReader(caller, new ReadResult(new InventoryResponse([], []), null));
        using var gate = new RefreshGate();
        var source = SnapshotChecks.Source(reader, new FakeTimeProvider(), 60, gate);
        await Assert.ThrowsAsync<OperationCanceledException>(() => source.GetAsync(caller.Token));
        await source.GetAsync(CancellationToken.None);
        Assert.Equal(2, reader.Calls);
    }

    [Fact]
    public async Task A_cancelled_caller_is_refused_even_when_a_snapshot_is_cachedAsync()
    {
        using var gate = new RefreshGate();
        var source = SnapshotChecks.Source(new ScriptedReader(new ReadResult(new InventoryResponse([], []), null)), new FakeTimeProvider(), 60, gate);
        await source.GetAsync(CancellationToken.None);
        await Assert.ThrowsAsync<OperationCanceledException>(() => source.GetAsync(new CancellationToken(true)));
    }

    [Fact]
    public async Task A_cache_window_of_zero_reads_on_every_callAsync()
    {
        var reader = new ScriptedReader(new ReadResult(new InventoryResponse([], []), null));
        using var gate = new RefreshGate();
        var source = SnapshotChecks.Source(reader, new FakeTimeProvider(), 0, gate);
        await source.GetAsync(CancellationToken.None);
        await source.GetAsync(CancellationToken.None);
        Assert.Equal(2, reader.Calls);
    }

    [Fact]
    public void New_SnapshotSource_null_SnapshotChecks_Cache_TimeProvider_System_60_new_RefreshGate_SnapshotChecks_Deadline_TimeProvider_System_1000_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SnapshotSource(null!, SnapshotChecks.Cache(TimeProvider.System, 60), new RefreshGate(), SnapshotChecks.Deadline(TimeProvider.System, 1000)));
    }

    [Fact]
    public void New_SnapshotSource_new_ScriptedReader_new_ReadResult_null_null_null_new_RefreshGate_SnapshotChecks_Deadline_TimeProvider_System_1000_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SnapshotSource(new ScriptedReader(new ReadResult(null, null)), null!, new RefreshGate(), SnapshotChecks.Deadline(TimeProvider.System, 1000)));
    }

    [Fact]
    public void New_SnapshotSource_new_ScriptedReader_new_ReadResult_null_null_SnapshotChecks_Cache_TimeProvider_System_60_null_SnapshotChecks_Deadline_TimeProvider_System_1000_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SnapshotSource(new ScriptedReader(new ReadResult(null, null)), SnapshotChecks.Cache(TimeProvider.System, 60), null!, SnapshotChecks.Deadline(TimeProvider.System, 1000)));
    }

    [Fact]
    public void New_SnapshotSource_new_ScriptedReader_new_ReadResult_null_null_SnapshotChecks_Cache_TimeProvider_System_60_new_RefreshGate_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SnapshotSource(new ScriptedReader(new ReadResult(null, null)), SnapshotChecks.Cache(TimeProvider.System, 60), new RefreshGate(), null!));
    }
}
