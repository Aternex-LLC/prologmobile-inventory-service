using System.Globalization;
using Inventory.Api;
using Inventory.Mock;

namespace Inventory.Tests;

public sealed class MockCatalogTests
{
    [Fact]
    public void Catalog_rejects_page_size_below_the_minimum()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(MockCatalog.Records(1), 1, 0));
    }

    [Fact]
    public void Both_page_overloads_return_equal_pages_for_the_same_records()
    {
        var eager = MockCatalog.Page(MockCatalog.Records(7), 2, 5);
        var lazy = MockCatalog.Page(new LazyMockRecords(7), 2, 5);
        Assert.True(lazy.Records!.SequenceEqual(eager.Records!));
        Assert.Equal((eager.Page, eager.PageSize, eager.TotalPages, eager.TotalRecords), (lazy.Page, lazy.PageSize, lazy.TotalPages, lazy.TotalRecords));
    }

    [Fact]
    public void Catalog_page_returns_the_requested_slice()
    {
        var page = MockCatalog.Page(MockCatalog.Records(3), 2, 2);
        Assert.Equal((2, 2, 2, 3), (page.Page, page.PageSize, page.TotalPages, page.TotalRecords));
        Assert.True(page.Records!.Select(record => record!.Id).SequenceEqual(new int?[] { 1003 }));
    }

    [Fact]
    public void Catalog_record_index_limits_are_enforced()
    {
        var low = Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Record(0));
        Assert.Equal("index", low.ParamName);
        Assert.Equal((object)0, low.ActualValue);
        var negative = Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Record(-1));
        Assert.Equal("index", negative.ParamName);
        var high = Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Record(1000001));
        Assert.Equal("index", high.ParamName);
        Assert.Equal((object)1000001, high.ActualValue);
        Assert.Equal(1001000, MockCatalog.Record(1000000).Id);
    }

    [Fact]
    public void Catalog_count_upper_limit_is_enforced_before_creating_records()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Records(1000001));
        Assert.Equal("count", error.ParamName);
        Assert.Equal((object)1000001, error.ActualValue);
        Assert.Equal(1000000, MockCatalog.Records(1000000).Count);
    }

    [Fact]
    public void MockCatalog_Record_1_is_new_SourceRecord_1001_Item_001_Furniture_1_37m_1_2026_09_01T01_37_00Z()
    {
        Assert.Equal(new SourceRecord(1001, "Item 001", "Furniture", 1.37m, 1, "2026-09-01T01:37:00Z"), MockCatalog.Record(1));
    }

    [Fact]
    public void MockCatalog_Record_5_Category_is_Toys()
    {
        Assert.Equal("Toys", MockCatalog.Record(5).Category);
    }

    [Fact]
    public void MockCatalog_Record_6_Category_is_Electronics()
    {
        Assert.Equal("Electronics", MockCatalog.Record(6).Category);
    }

    [Fact]
    public void MockCatalog_Record_7_Category_is_Furniture()
    {
        Assert.Equal("Furniture", MockCatalog.Record(7).Category);
    }

    [Fact]
    public void MockCatalog_Record_20_LastUpdated_is_2026_09_02T08_20_00Z()
    {
        Assert.Equal("2026-09-02T08:20:00Z", MockCatalog.Record(20).LastUpdated);
    }

    [Fact]
    public void MockCatalog_Record_21_LastUpdated_is_2026_09_01T00_37_00Z()
    {
        Assert.Equal("2026-09-01T00:37:00Z", MockCatalog.Record(21).LastUpdated);
    }

    [Fact]
    public void MockCatalog_Record_7_Price_is_3_595m()
    {
        Assert.Equal(3.595m, MockCatalog.Record(7).Price);
    }

    [Fact]
    public void MockCatalog_Record_135_Price_is_50_95m()
    {
        Assert.Equal(50.95m, MockCatalog.Record(135).Price);
    }

    [Fact]
    public void MockCatalog_Record_136_Price_is_1_32m()
    {
        Assert.Equal(1.32m, MockCatalog.Record(136).Price);
    }

    [Fact]
    public void MockCatalog_Record_5_Quantity_is_0()
    {
        Assert.Equal(0, MockCatalog.Record(5).Quantity);
    }

    [Fact]
    public void MockCatalog_Record_23_Quantity_is_0()
    {
        Assert.Equal(0, MockCatalog.Record(23).Quantity);
    }

    [Fact]
    public void MockCatalog_Record_24_Quantity_is_1()
    {
        Assert.Equal(1, MockCatalog.Record(24).Quantity);
    }

    [Fact]
    public void MockCatalog_Records_157_Count_is_157()
    {
        Assert.Equal(157, MockCatalog.Records(157).Count);
    }

    [Fact]
    public void Catalog_records_cannot_be_mutated_through_a_list_interface()
    {
        var records = (IList<SourceRecord>)MockCatalog.Records(2);
        Assert.True(records.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => records.Add(MockCatalog.Record(3)));
        Assert.Throws<NotSupportedException>(() => records[0] = MockCatalog.Record(3));
        Assert.True(records.Select(record => record.Id).SequenceEqual(new int?[] { 1001, 1002 }));
    }

    [Fact]
    public void Page_records_are_a_read_only_snapshot()
    {
        var source = MockCatalog.Records(2).ToList();
        var records = (IList<SourceRecord?>)MockCatalog.Page(source, 1, 2).Records!;
        Assert.True(records.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => records.Add(MockCatalog.Record(3)));
        Assert.Throws<NotSupportedException>(() => records[0] = MockCatalog.Record(3));
        source.Clear();
        Assert.True(records.Select(record => record!.Id).SequenceEqual(new int?[] { 1001, 1002 }));
    }

    [Fact]
    public void A_negative_record_count_reports_the_rejected_value()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Records(-1));
        Assert.Equal("count", error.ParamName);
        Assert.Equal((object)(-1), error.ActualValue);
    }

    [Fact]
    public void Catalog_lower_count_boundary_accepts_zero_and_rejects_negative_one()
    {
        Assert.False(MockCatalog.Records(0).Any());
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Records(-1));
        Assert.Equal("count", error.ParamName);
    }

    [Fact]
    public void Paging_minimum_arguments_and_derived_offset_boundaries()
    {
        var records = MockCatalog.Records(2);
        var first = MockCatalog.Page(records, 1, 1);
        Assert.Equal(1, first.Page);
        Assert.Equal(1, first.PageSize);
        Assert.True(first.Records!.Select(record => record!.Id).SequenceEqual(new int?[] { 1001 }));
        Assert.True(MockCatalog.Page(records, 2, 1).Records!.Select(record => record!.Id).SequenceEqual(new int?[] { 1002 }));
        Assert.False(MockCatalog.Page(records, 3, 1).Records!.Any());
        Assert.False(MockCatalog.Page(records, 4, 1).Records!.Any());
        var pageError = Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(records, 0, 1));
        Assert.Equal("page", pageError.ParamName);
        var sizeError = Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(records, 1, 0));
        Assert.Equal("pageSize", sizeError.ParamName);
    }

    [Fact]
    public void An_empty_catalog_has_no_records_and_zero_page_totals()
    {
        var records = MockCatalog.Records(0);
        var page = MockCatalog.Page(records, 1, 5);
        Assert.False(records.Any());
        Assert.False(page.Records!.Any());
        Assert.Equal((1, 5, 0, 0), (page.Page, page.PageSize, page.TotalPages, page.TotalRecords));
    }

    [Fact]
    public void MockCatalog_Page_MockCatalog_Records_7_2_5_is_Page_2_PageSize_5_TotalPages_2_TotalRecords_7()
    {
        Assert.True(MockCatalog.Page(MockCatalog.Records(7), 2, 5) is { Page: 2, PageSize: 5, TotalPages: 2, TotalRecords: 7 });
    }

    [Fact]
    public void MockCatalog_Page_MockCatalog_Records_10_2_5_TotalPages_is_2()
    {
        Assert.Equal(2, MockCatalog.Page(MockCatalog.Records(10), 2, 5).TotalPages);
    }

    [Fact]
    public void MockCatalog_Page_MockCatalog_Records_7_1_PageRules_MaxPageSize_TotalPages_is_1()
    {
        Assert.Equal(1, MockCatalog.Page(MockCatalog.Records(7), 1, PageRules.MaxPageSize).TotalPages);
    }

    [Fact]
    public void MockCatalog_Page_MockCatalog_Records_7_1_PageRules_MaxPageSize_1_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(MockCatalog.Records(7), 1, PageRules.MaxPageSize + 1));
    }

    [Fact]
    public void MockCatalog_Page_MockCatalog_Records_7_1_int_MaxValue_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(MockCatalog.Records(7), 1, int.MaxValue));
    }

    [Fact]
    public void MockCatalog_Page_MockCatalog_Records_7_1_5_Records_Select_record_record_Id_ToArray_SequenceEqual_new_int_1001_1002_1003_1004_1005()
    {
        Assert.True(MockCatalog.Page(MockCatalog.Records(7), 1, 5).Records!.Select(record => record!.Id).ToArray().SequenceEqual(new int?[] { 1001, 1002, 1003, 1004, 1005 }));
    }

    [Fact]
    public void MockCatalog_Page_MockCatalog_Records_7_2_5_Records_Select_record_record_Id_ToArray_SequenceEqual_Enumerable_Range_6_2_Select_index_MockCatalog_Record_index_Id()
    {
        Assert.True(MockCatalog.Page(MockCatalog.Records(7), 2, 5).Records!.Select(record => record!.Id).ToArray().SequenceEqual(Enumerable.Range(6, 2).Select(index => MockCatalog.Record(index).Id)));
    }

    [Fact]
    public void MockCatalog_Page_MockCatalog_Records_7_3_5_Records_Count_is_0()
    {
        Assert.True(MockCatalog.Page(MockCatalog.Records(7), 3, 5).Records!.Count is 0);
    }

    [Fact]
    public void MockCatalog_Page_MockCatalog_Records_157_171798693_25_Records_Count_is_0()
    {
        Assert.True(MockCatalog.Page(MockCatalog.Records(157), 171798693, 25).Records!.Count is 0);
    }

    [Fact]
    public void MockCatalog_Page_MockCatalog_Records_7_1_5_Page_is_1()
    {
        Assert.Equal(1, MockCatalog.Page(MockCatalog.Records(7), 1, 5).Page);
    }

    [Fact]
    public void MockCatalog_Page_MockCatalog_Records_7_1_1_PageSize_is_1()
    {
        Assert.Equal(1, MockCatalog.Page(MockCatalog.Records(7), 1, 1).PageSize);
    }

    [Fact]
    public void MockCatalog_Page_MockCatalog_Records_7_0_5_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(MockCatalog.Records(7), 0, 5));
    }

    [Fact]
    public void MockCatalog_Page_MockCatalog_Records_7_1_0_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(MockCatalog.Records(7), 1, 0));
    }

    [Fact]
    public void MockCatalog_Page_IReadOnlyList_SourceRecord_null_1_5_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => MockCatalog.Page((IReadOnlyList<SourceRecord>)null!, 1, 5));
    }

    [Fact]
    public void MockCatalog_Page_LazyMockRecords_null_1_5_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => MockCatalog.Page((LazyMockRecords)null!, 1, 5));
    }

    [Fact]
    public void Both_catalog_page_overloads_accept_empty_non_null_records_at_minimum_limits()
    {
        var eager = MockCatalog.Page(Array.Empty<SourceRecord>(), 1, PageRules.MinPageSize);
        var lazy = MockCatalog.Page(new LazyMockRecords(0), 1, PageRules.MinPageSize);
        Assert.Equal((1, 1, 0, 0, 0), (eager.Page, eager.PageSize, eager.TotalPages, eager.TotalRecords, eager.Records!.Count));
        Assert.Equal((1, 1, 0, 0, 0), (lazy.Page, lazy.PageSize, lazy.TotalPages, lazy.TotalRecords, lazy.Records!.Count));
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(new LazyMockRecords(0), 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(new LazyMockRecords(0), 1, 0));
    }

    [Fact]
    public void Both_page_overloads_enforce_every_paging_boundary()
    {
        var eager = MockCatalog.Records(1);
        var lazy = new LazyMockRecords(1);
        Assert.Throws<ArgumentNullException>(() => MockCatalog.Page((IReadOnlyList<SourceRecord>)null!, 1, PageRules.MinPageSize));
        Assert.Throws<ArgumentNullException>(() => MockCatalog.Page((LazyMockRecords)null!, 1, PageRules.MinPageSize));
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(eager, 0, PageRules.MinPageSize));
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(lazy, 0, PageRules.MinPageSize));
        Assert.Single(MockCatalog.Page(eager, 1, PageRules.MinPageSize).Records!);
        Assert.Single(MockCatalog.Page(lazy, 1, PageRules.MinPageSize).Records!);
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(eager, 1, PageRules.MinPageSize - 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(lazy, 1, PageRules.MinPageSize - 1));
        Assert.Equal(PageRules.MaxPageSize, MockCatalog.Page(eager, 1, PageRules.MaxPageSize).PageSize);
        Assert.Equal(PageRules.MaxPageSize, MockCatalog.Page(lazy, 1, PageRules.MaxPageSize).PageSize);
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(eager, 1, PageRules.MaxPageSize + 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(lazy, 1, PageRules.MaxPageSize + 1));
    }

    [Fact]
    public void Both_page_overloads_accept_maximum_page_and_offsets_beyond_int_range()
    {
        var eager = MockCatalog.Records(1);
        var lazy = new LazyMockRecords(1);
        Assert.Empty(MockCatalog.Page(eager, 85899346, 25).Records!);
        Assert.Empty(MockCatalog.Page(eager, 85899347, 25).Records!);
        Assert.Empty(MockCatalog.Page(lazy, 85899346, 25).Records!);
        Assert.Empty(MockCatalog.Page(lazy, 85899347, 25).Records!);
        Assert.Equal(int.MaxValue, MockCatalog.Page(eager, int.MaxValue, PageRules.MaxPageSize).Page);
        Assert.Equal(int.MaxValue, MockCatalog.Page(lazy, int.MaxValue, PageRules.MaxPageSize).Page);
    }

    [Fact]
    public void Count_limits_hold_on_both_sides()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Records((0) - 1).Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Records((1000000) + 1).Count);
        Assert.True(Record.Exception(() => MockCatalog.Records(0).Count) is null);
        Assert.True(Record.Exception(() => MockCatalog.Records(1000000).Count) is null);
    }

    [Fact]
    public void Index_limits_hold_on_both_sides()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Record((1) - 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Record((1000000) + 1));
        Assert.True(Record.Exception(() => MockCatalog.Record(1)) is null);
        Assert.True(Record.Exception(() => MockCatalog.Record(1000000)) is null);
    }

    [Fact]
    public void Page_limits_hold_on_both_sides()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(MockCatalog.Records(7), (1) - 1, 5));
        Assert.True(Record.Exception(() => MockCatalog.Page(MockCatalog.Records(7), 1, 5)) is null);
    }

    [Fact]
    public void PageSize_limits_hold_on_both_sides()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(MockCatalog.Records(7), 1, (PageRules.MinPageSize) - 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => MockCatalog.Page(MockCatalog.Records(7), 1, (PageRules.MaxPageSize) + 1));
        Assert.True(Record.Exception(() => MockCatalog.Page(MockCatalog.Records(7), 1, PageRules.MinPageSize)) is null);
        Assert.True(Record.Exception(() => MockCatalog.Page(MockCatalog.Records(7), 1, PageRules.MaxPageSize)) is null);
    }
}
