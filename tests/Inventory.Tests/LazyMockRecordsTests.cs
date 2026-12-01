using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Inventory.Api;
using Inventory.Mock;

namespace Inventory.Tests;

public sealed class LazyMockRecordsTests
{
    [Fact]
    public void Repeated_index_access_returns_the_same_record_instance()
    {
        var records = new LazyMockRecords(1);
        Assert.True(object.ReferenceEquals(records[0], records[0]));
    }

    [Fact]
    public void Enumeration_captures_a_snapshot_before_iteration()
    {
        var version = 0;
        var records = new LazyMockRecords(2, index => MockCatalog.Record(index) with { Name = $"Version {version}" });
        using var snapshot = records.GetEnumerator();
        version = 1;
        Assert.True(snapshot.MoveNext());
        Assert.Equal("Version 0", snapshot.Current.Name);
        Assert.True(snapshot.MoveNext());
        Assert.Equal("Version 0", snapshot.Current.Name);
        Assert.False(snapshot.MoveNext());
    }

    [Fact]
    public void Enumerators_do_not_expose_a_mutable_collection()
    {
        var records = new LazyMockRecords(1);
        using var snapshot = records.GetEnumerator();
        Assert.False(snapshot is ICollection<SourceRecord>);
        Assert.True(snapshot.MoveNext());
        Assert.Equal(MockCatalog.Record(1), snapshot.Current);
    }

    [Fact]
    public void Zero_count_never_invokes_the_factory()
    {
        var created = new List<int>();
        var records = new LazyMockRecords(0, index => { created.Add(index); return MockCatalog.Record(index); });
        Assert.Equal(0, records.Count);
        using var snapshot = records.GetEnumerator();
        Assert.False(snapshot.MoveNext());
        Assert.Empty(created);
        Assert.Throws<ArgumentOutOfRangeException>(() => new LazyMockRecords(-1));
    }

    [Fact]
    public void Lazy_count_guard_accepts_zero_and_rejects_negative_one()
    {
        var records = new LazyMockRecords(0);
        Assert.True(records.Count is 0);
        Assert.Equal(0, records.Count);
        using var empty = records.GetEnumerator();
        Assert.False(empty.MoveNext());
        Assert.Throws<ArgumentOutOfRangeException>(() => records[0]);
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => new LazyMockRecords(-1));
        Assert.Equal("count", error.ParamName);
        Assert.Equal((object)(-1), error.ActualValue);
    }

    [Fact]
    public void Lazy_records_only_create_read_indices_and_cache_them()
    {
        var created = new List<int>();
        var records = new LazyMockRecords(3, index => { created.Add(index); return MockCatalog.Record(index); });
        Assert.Equal(3, records.Count);
        Assert.True(created.Count is 0);
        var last = records[2];
        Assert.Equal(MockCatalog.Record(3), last);
        Assert.True(created.Count is 1);
        Assert.True(object.ReferenceEquals(last, records[2]));
        Assert.True(created.Count is 1);
        Assert.Equal(MockCatalog.Record(1), records[0]);
        Assert.Equal(2, created.Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => records[-1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => records[3]);
        Assert.True(Enumerable.Range(0, records.Count).Select(index => records[index].Id).SequenceEqual(Enumerable.Range(1, 3).Select(index => MockCatalog.Record(index).Id)));
        Assert.Equal(3, created.Count);
        Assert.Equal(3, Enumerable.Range(0, records.Count).Select(index => records[index]).Count());
    }

    [Fact]
    public void Paging_lazy_records_only_creates_the_requested_slice()
    {
        var created = new List<int>();
        var records = new LazyMockRecords(7, index => { created.Add(index); return MockCatalog.Record(index); });
        var page = MockCatalog.Page(records, 2, 5);
        Assert.True(page.Records!.Select(record => record!.Id).SequenceEqual(Enumerable.Range(6, 2).Select(index => MockCatalog.Record(index).Id)));
        Assert.Equal(2, created.Count);
        Assert.Contains(6, created);
        Assert.Contains(7, created);
        Assert.True(MockCatalog.Page(records, 3, 5).Records!.Count is 0);
        Assert.Equal(2, created.Count);
        var first = MockCatalog.Page(records, 1, 5);
        Assert.Equal(5, first.Records!.Count);
        Assert.Equal(7, created.Count);
    }

    [Fact]
    public void Count_limits_hold_on_both_sides()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LazyMockRecords(-1));
        Assert.True(Record.Exception(() => new LazyMockRecords(0)) is null);
    }

    [Fact]
    public void Index_limits_hold_on_both_sides()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LazyMockRecords(3)[-1]);
        Assert.True(Record.Exception(() => new LazyMockRecords(3)[0]) is null);
    }
}
