using Inventory.Api;

namespace Inventory.Tests;

public sealed class CollectorSettingsTests
{
    [Fact]
    public void New_CollectorSettings_PageRules_MinPageSize_1_1_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CollectorSettings(PageRules.MinPageSize - 1, 1));
    }

    [Fact]
    public void New_CollectorSettings_PageRules_MinPageSize_1_PageSize_is_PageRules_MinPageSize()
    {
        Assert.Equal(PageRules.MinPageSize, new CollectorSettings(PageRules.MinPageSize, 1).PageSize);
    }

    [Fact]
    public void New_CollectorSettings_PageRules_MaxPageSize_1_PageSize_is_PageRules_MaxPageSize()
    {
        Assert.Equal(PageRules.MaxPageSize, new CollectorSettings(PageRules.MaxPageSize, 1).PageSize);
    }

    [Fact]
    public void New_CollectorSettings_PageRules_MaxPageSize_1_1_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CollectorSettings(PageRules.MaxPageSize + 1, 1));
    }

    [Fact]
    public void New_CollectorSettings_PageRules_MinPageSize_0_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CollectorSettings(PageRules.MinPageSize, 0));
    }

    [Fact]
    public void New_CollectorSettings_PageRules_MinPageSize_1_MaxPages_is_1()
    {
        Assert.Equal(1, new CollectorSettings(PageRules.MinPageSize, 1).MaxPages);
    }

    [Fact]
    public void New_CollectorSettings_PageRules_MinPageSize_1000000_MaxPages_is_1000000()
    {
        Assert.Equal(1000000, new CollectorSettings(PageRules.MinPageSize, 1000000).MaxPages);
    }

    [Fact]
    public void New_CollectorSettings_PageRules_MinPageSize_1000001_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CollectorSettings(PageRules.MinPageSize, 1000001));
    }

    [Fact]
    public void ConcurrencyLimit_limits_hold_on_both_sides()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CollectorSettings(1, 1, (1) - 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CollectorSettings(1, 1, (10000) + 1));
        Assert.True(Record.Exception(() => new CollectorSettings(1, 1, 1)) is null);
        Assert.True(Record.Exception(() => new CollectorSettings(1, 1, 10000)) is null);
    }

    [Fact]
    public void PageSize_limits_hold_on_both_sides()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CollectorSettings((PageRules.MinPageSize) - 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CollectorSettings((PageRules.MaxPageSize) + 1, 1));
        Assert.True(Record.Exception(() => new CollectorSettings(PageRules.MinPageSize, 1)) is null);
        Assert.True(Record.Exception(() => new CollectorSettings(PageRules.MaxPageSize, 1)) is null);
    }

    [Fact]
    public void MaxPages_limits_hold_on_both_sides()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CollectorSettings(1, (1) - 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CollectorSettings(1, (1000000) + 1));
        Assert.True(Record.Exception(() => new CollectorSettings(1, 1)) is null);
        Assert.True(Record.Exception(() => new CollectorSettings(1, 1000000)) is null);
    }
}
