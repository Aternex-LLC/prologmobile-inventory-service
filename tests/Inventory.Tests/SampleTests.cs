using System.Globalization;
using Inventory.Api;
using Inventory.Tests;

namespace Inventory.Tests;

public sealed class SampleTests
{
    [Fact]
    public void Sample_ValidRecords_0_Count_is_0()
    {
        Assert.True(Sample.ValidRecords(0).Count is 0);
    }

    [Fact]
    public void Sample_ValidRecords_minus_1_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Sample.ValidRecords(-1));
    }

    [Fact]
    public void Sample_Page_1_0_1_0_PageSize_is_0()
    {
        Assert.Equal(0, Sample.Page(1, 0, 1, 0).PageSize);
    }

    [Fact]
    public void Sample_Page_1_1_1_0_PageSize_is_1()
    {
        Assert.Equal(1, Sample.Page(1, 1, 1, 0).PageSize);
    }

    [Fact]
    public void Sample_Page_1_25_1_0_PageSize_is_25()
    {
        Assert.Equal(25, Sample.Page(1, 25, 1, 0).PageSize);
    }

    [Fact]
    public void Sample_Page_1_26_1_0_PageSize_is_26()
    {
        Assert.Equal(26, Sample.Page(1, 26, 1, 0).PageSize);
    }

    [Fact]
    public void Upstream_returns_empty_pages_at_and_beyond_the_offset_limit()
    {
        var source = Sample.Upstream(Sample.ValidRecords(5));
        Assert.Equal(2147483625, Sample.Offset(85899346, 25));
        Assert.Equal(int.MaxValue, Sample.Offset(85899347, 25));
        Assert.True(Assert.IsType<PageLoaded>(source.Answer(85899346, 25)).Page.Records!.Count is 0);
        Assert.True(Assert.IsType<PageLoaded>(source.Answer(85899347, 25)).Page.Records!.Count is 0);
        Assert.True(Assert.IsType<PageLoaded>(source.Answer(171798693, 25)).Page.Records!.Count is 0);
        Assert.True(Assert.IsType<PageLoaded>(source.Answer(int.MaxValue, 25)).Page.Records!.Count is 0);
    }

    [Fact]
    public void Upstream_returns_an_empty_page_past_the_last_page()
    {
        var result = Assert.IsType<PageLoaded>(Sample.Upstream(Sample.ValidRecords(1)).Answer(2, 1));
        Assert.Equal(2, result.Page.Page);
        Assert.Equal(1, result.Page.TotalPages);
        Assert.True(result.Page.Records!.Count is 0);
    }

    [Fact]
    public void Assert_IsType_PageLoaded_Sample_Upstream_Sample_ValidRecords_1_Answer_1_1_Page_PageSize_is_1()
    {
        Assert.Equal(1, Assert.IsType<PageLoaded>(Sample.Upstream(Sample.ValidRecords(1)).Answer(1, 1)).Page.PageSize);
    }

    [Fact]
    public void Assert_IsType_PageLoaded_Sample_Upstream_Sample_ValidRecords_1_Answer_1_25_Page_PageSize_is_25()
    {
        Assert.Equal(25, Assert.IsType<PageLoaded>(Sample.Upstream(Sample.ValidRecords(1)).Answer(1, 25)).Page.PageSize);
    }

    [Fact]
    public void Assert_IsType_PageLoaded_Sample_Upstream_Sample_ValidRecords_1_Answer_1_1_Page_Page_is_1()
    {
        Assert.Equal(1, Assert.IsType<PageLoaded>(Sample.Upstream(Sample.ValidRecords(1)).Answer(1, 1)).Page.Page);
    }

    [Fact]
    public void Sample_Upstream_Sample_ValidRecords_1_Answer_0_1_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Sample.Upstream(Sample.ValidRecords(1)).Answer(0, 1));
    }

    [Fact]
    public void Sample_Upstream_Sample_ValidRecords_1_Answer_1_0_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Sample.Upstream(Sample.ValidRecords(1)).Answer(1, 0));
    }

    [Fact]
    public void Sample_Upstream_Sample_ValidRecords_1_Answer_1_26_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Sample.Upstream(Sample.ValidRecords(1)).Answer(1, 26));
    }
}
