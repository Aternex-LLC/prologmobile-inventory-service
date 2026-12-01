using System.ComponentModel.DataAnnotations;
using Inventory.Api;

namespace Inventory.Tests;

public sealed class SnapshotOptionsTests
{
    [Fact]
    public void New_SnapshotOptions_CacheSeconds_is_60()
    {
        Assert.Equal(60, new SnapshotOptions().CacheSeconds);
    }

    [Fact]
    public void New_SnapshotOptions_SnapshotTimeoutMs_is_120000()
    {
        Assert.Equal(120000, new SnapshotOptions().SnapshotTimeoutMs);
    }

    [Fact]
    public void SnapshotChecks_IsValid_new_SnapshotOptions_is_true()
    {
        Assert.True(SnapshotChecks.IsValid(new SnapshotOptions()));
    }

    [Fact]
    public void SnapshotChecks_IsValid_new_SnapshotOptions_CacheSeconds_0_is_true()
    {
        Assert.True(SnapshotChecks.IsValid(new SnapshotOptions { CacheSeconds = 0 }));
    }

    [Fact]
    public void SnapshotChecks_IsValid_new_SnapshotOptions_CacheSeconds_minus_1_is_false()
    {
        Assert.False(SnapshotChecks.IsValid(new SnapshotOptions { CacheSeconds = -1 }));
    }

    [Fact]
    public void SnapshotChecks_IsValid_new_SnapshotOptions_CacheSeconds_86401_is_false()
    {
        Assert.False(SnapshotChecks.IsValid(new SnapshotOptions { CacheSeconds = 86401 }));
    }

    [Fact]
    public void SnapshotChecks_IsValid_new_SnapshotOptions_SnapshotTimeoutMs_999_is_false()
    {
        Assert.False(SnapshotChecks.IsValid(new SnapshotOptions { SnapshotTimeoutMs = 999 }));
    }

    [Fact]
    public void SnapshotChecks_IsValid_new_SnapshotOptions_SnapshotTimeoutMs_3600001_is_false()
    {
        Assert.False(SnapshotChecks.IsValid(new SnapshotOptions { SnapshotTimeoutMs = 3600001 }));
    }

    [Fact]
    public void SnapshotChecks_IsValid_new_SnapshotOptions_CacheSeconds_86400_is_true()
    {
        Assert.True(SnapshotChecks.IsValid(new SnapshotOptions { CacheSeconds = 86400 }));
    }

    [Fact]
    public void SnapshotChecks_IsValid_new_SnapshotOptions_SnapshotTimeoutMs_1000_is_true()
    {
        Assert.True(SnapshotChecks.IsValid(new SnapshotOptions { SnapshotTimeoutMs = 1000 }));
    }

    [Fact]
    public void SnapshotChecks_IsValid_new_SnapshotOptions_SnapshotTimeoutMs_3600000_is_true()
    {
        Assert.True(SnapshotChecks.IsValid(new SnapshotOptions { SnapshotTimeoutMs = 3600000 }));
    }
}
