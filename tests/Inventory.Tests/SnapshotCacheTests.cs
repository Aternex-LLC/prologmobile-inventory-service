using System.Diagnostics.CodeAnalysis;
using Inventory.Api;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Inventory.Tests;

public sealed class SnapshotCacheTests
{
    [Fact]
    public void A_stored_snapshot_is_served_until_the_cache_window_ends()
    {
        var time = new FakeTimeProvider();
        var cache = SnapshotChecks.Cache(time, 60);
        var snapshot = new InventoryResponse([], []);
        cache.Store(snapshot);
        Assert.True(cache.TryGet(out var first) && ReferenceEquals(first, snapshot));
        time.Advance(TimeSpan.FromSeconds(59));
        Assert.True(cache.TryGet(out var later) && ReferenceEquals(later, snapshot));
        time.Advance(TimeSpan.FromSeconds(1));
        Assert.False(cache.TryGet(out var expired));
        Assert.Null(expired);
    }

    [Fact]
    public void A_snapshot_stored_later_replaces_the_earlier_one()
    {
        var cache = SnapshotChecks.Cache(new FakeTimeProvider(), 60);
        var newer = new InventoryResponse([], []);
        cache.Store(new InventoryResponse([], []));
        cache.Store(newer);
        Assert.True(cache.TryGet(out var served) && ReferenceEquals(served, newer));
    }

    [Fact]
    public void Nothing_is_served_before_a_snapshot_is_stored()
    {
        Assert.False(SnapshotChecks.Cache(new FakeTimeProvider(), 60).TryGet(out _));
    }

    [Fact]
    public void A_cache_window_of_zero_turns_caching_off()
    {
        var cache = SnapshotChecks.Cache(new FakeTimeProvider(), 0);
        cache.Store(new InventoryResponse([], []));
        Assert.False(cache.TryGet(out _));
    }

    [Fact]
    public void New_SnapshotCache_null_Options_Create_new_SnapshotOptions_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SnapshotCache(null!, Options.Create(new SnapshotOptions())));
    }

    [Fact]
    public void New_SnapshotCache_new_FakeTimeProvider_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SnapshotCache(new FakeTimeProvider(), null!));
    }

    [Fact]
    public void SnapshotChecks_Cache_new_FakeTimeProvider_60_Store_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => SnapshotChecks.Cache(new FakeTimeProvider(), 60).Store(null!));
    }
}
