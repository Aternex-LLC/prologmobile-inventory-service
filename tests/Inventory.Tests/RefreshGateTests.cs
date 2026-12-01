using Inventory.Api;

namespace Inventory.Tests;

public sealed class RefreshGateTests
{
    [Fact]
    public async Task Exclusive_work_runs_one_at_a_timeAsync()
    {
        using var gate = new RefreshGate();
        var release = new TaskCompletionSource<int>();
        var first = gate.ExclusiveAsync(token => release.Task, CancellationToken.None);
        var second = gate.ExclusiveAsync(token => Task.FromResult(2), CancellationToken.None);
        Assert.False(second.IsCompleted);
        release.SetResult(1);
        Assert.Equal(1, await first);
        Assert.Equal(2, await second);
    }

    [Fact]
    public async Task Waiting_for_exclusive_work_honours_the_callers_cancellationAsync()
    {
        using var gate = new RefreshGate();
        await Assert.ThrowsAsync<TaskCanceledException>(() => gate.ExclusiveAsync(token => Task.FromResult(1), new CancellationToken(true)));
    }

    [Fact]
    public async Task Exclusive_work_must_be_givenAsync()
    {
        using var gate = new RefreshGate();
        await Assert.ThrowsAsync<ArgumentNullException>(() => gate.ExclusiveAsync<int>(null!, CancellationToken.None));
    }

    [Fact]
    public async Task A_disposed_gate_refuses_exclusive_workAsync()
    {
        using var gate = new RefreshGate();
        gate.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => gate.ExclusiveAsync(token => Task.FromResult(1), CancellationToken.None));
    }

    [Fact]
    public async Task A_cancelled_queued_waiter_releases_no_permit_and_later_work_runsAsync()
    {
        using var gate = new RefreshGate();
        var release = new TaskCompletionSource<int>();
        using var caller = new CancellationTokenSource();
        var first = gate.ExclusiveAsync(token => release.Task, CancellationToken.None);
        var second = gate.ExclusiveAsync(token => Task.FromResult(2), caller.Token);
        await caller.CancelAsync();
        await Assert.ThrowsAsync<OperationCanceledException>(() => second);
        var third = gate.ExclusiveAsync(token => Task.FromResult(3), CancellationToken.None);
        Assert.False(third.IsCompleted);
        release.SetResult(1);
        Assert.Equal(1, await first);
        Assert.Equal(3, await third);
    }
}
