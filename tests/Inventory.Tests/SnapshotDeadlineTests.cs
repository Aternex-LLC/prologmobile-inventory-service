using Inventory.Api;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Inventory.Tests;

public sealed class SnapshotDeadlineTests
{
    [Fact]
    public async Task A_result_assembled_after_the_deadline_is_refusedAsync()
    {
        var time = new FakeTimeProvider();
        var deadline = SnapshotChecks.Deadline(time, 1000);
        var result = await deadline.RunAsync(token => { time.Advance(TimeSpan.FromSeconds(2)); return Task.FromResult(new ReadResult(new InventoryResponse([], []), null)); }, CancellationToken.None);
        Assert.Equal(new ReadResult(null, new CollectFailed(Problem.SnapshotTimeout, 0, 0, 0)), result);
    }

    [Fact]
    public async Task A_result_within_the_deadline_is_returnedAsync()
    {
        var snapshot = new InventoryResponse([], []);
        var result = await SnapshotChecks.Deadline(new FakeTimeProvider(), 1000).RunAsync(token => Task.FromResult(new ReadResult(snapshot, null)), CancellationToken.None);
        Assert.True(ReferenceEquals(result.Snapshot, snapshot));
    }

    [Fact]
    public async Task The_read_is_given_a_token_that_the_deadline_cancelsAsync()
    {
        var time = new FakeTimeProvider();
        var seen = CancellationToken.None;
        await SnapshotChecks.Deadline(time, 1000).RunAsync(token => { seen = token; time.Advance(TimeSpan.FromSeconds(2)); return Task.FromResult(new ReadResult(null, null)); }, CancellationToken.None);
        Assert.True(seen.IsCancellationRequested);
    }

    [Fact]
    public async Task The_read_is_given_a_token_linked_to_the_callersAsync()
    {
        using var caller = new CancellationTokenSource();
        var seen = CancellationToken.None;
        await Assert.ThrowsAsync<OperationCanceledException>(() => SnapshotChecks.Deadline(new FakeTimeProvider(), 1000).RunAsync(async token => { seen = token; await caller.CancelAsync(); return new ReadResult(null, null); }, caller.Token));
        Assert.True(seen.IsCancellationRequested);
    }

    [Fact]
    public async Task A_read_cancelled_by_the_caller_is_not_reported_lateAsync()
    {
        using var caller = new CancellationTokenSource();
        await Assert.ThrowsAsync<OperationCanceledException>(() => SnapshotChecks.Deadline(new FakeTimeProvider(), 1000).RunAsync(async token => { await caller.CancelAsync(); token.ThrowIfCancellationRequested(); return new ReadResult(null, null); }, caller.Token));
    }

    [Fact]
    public async Task A_read_stopped_by_the_deadline_is_reported_lateAsync()
    {
        var time = new FakeTimeProvider();
        var result = await SnapshotChecks.Deadline(time, 1000).RunAsync(token => { time.Advance(TimeSpan.FromSeconds(2)); token.ThrowIfCancellationRequested(); return Task.FromResult(new ReadResult(null, null)); }, CancellationToken.None);
        Assert.Equal(new ReadResult(null, new CollectFailed(Problem.SnapshotTimeout, 0, 0, 0)), result);
    }

    [Fact]
    public async Task A_missing_read_is_refusedAsync()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => SnapshotChecks.Deadline(new FakeTimeProvider(), 1000).RunAsync(null!, CancellationToken.None));
    }

    [Fact]
    public async Task A_caller_cancellation_at_the_deadline_instant_is_still_cancellationAsync()
    {
        var time = new FakeTimeProvider();
        using var caller = new CancellationTokenSource();
        await Assert.ThrowsAsync<OperationCanceledException>(() => SnapshotChecks.Deadline(time, 1000).RunAsync(async token => { time.Advance(TimeSpan.FromSeconds(2)); await caller.CancelAsync(); token.ThrowIfCancellationRequested(); return new ReadResult(null, null); }, caller.Token));
    }

    [Fact]
    public async Task A_result_at_the_exact_deadline_is_refusedAsync()
    {
        var time = new FakeTimeProvider();
        var snapshot = new InventoryResponse([], []);
        var early = await SnapshotChecks.Deadline(time, 1000).RunAsync(token => { time.Advance(TimeSpan.FromMilliseconds(999)); return Task.FromResult(new ReadResult(snapshot, null)); }, CancellationToken.None);
        Assert.True(ReferenceEquals(early.Snapshot, snapshot));
        var exact = await SnapshotChecks.Deadline(time, 1000).RunAsync(token => { time.Advance(TimeSpan.FromMilliseconds(1000)); return Task.FromResult(new ReadResult(snapshot, null)); }, CancellationToken.None);
        Assert.Equal(new ReadResult(null, new CollectFailed(Problem.SnapshotTimeout, 0, 0, 0)), exact);
    }

    [Fact]
    public void New_SnapshotDeadline_null_Options_Create_new_SnapshotOptions_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SnapshotDeadline(null!, Options.Create(new SnapshotOptions())));
    }

    [Fact]
    public void New_SnapshotDeadline_TimeProvider_System_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SnapshotDeadline(TimeProvider.System, null!));
    }
}
