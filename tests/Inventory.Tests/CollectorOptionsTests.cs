using System.ComponentModel.DataAnnotations;
using Inventory.Api;

namespace Inventory.Tests;

public sealed class CollectorOptionsTests
{
    [Fact]
    public void New_CollectorOptions_PageSize_is_25()
    {
        Assert.Equal(25, new CollectorOptions().PageSize);
    }

    [Fact]
    public void New_CollectorOptions_MaxPages_is_1000()
    {
        Assert.Equal(1000, new CollectorOptions().MaxPages);
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_PageSize_0_is_false()
    {
        Assert.False(CollectorChecks.IsValid(new CollectorOptions { PageSize = 0 }));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_PageSize_1_is_true()
    {
        Assert.True(CollectorChecks.IsValid(new CollectorOptions { PageSize = 1 }));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_PageSize_25_is_true()
    {
        Assert.True(CollectorChecks.IsValid(new CollectorOptions { PageSize = 25 }));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_PageSize_PageRules_MaxPageSize_is_true()
    {
        Assert.True(CollectorChecks.IsValid(new CollectorOptions { PageSize = PageRules.MaxPageSize }));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_PageSize_PageRules_MaxPageSize_1_is_false()
    {
        Assert.False(CollectorChecks.IsValid(new CollectorOptions { PageSize = PageRules.MaxPageSize + 1 }));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_MaxPages_0_is_false()
    {
        Assert.False(CollectorChecks.IsValid(new CollectorOptions { MaxPages = 0 }));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_MaxPages_1_is_true()
    {
        Assert.True(CollectorChecks.IsValid(new CollectorOptions { MaxPages = 1 }));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_MaxPages_1000000_is_true()
    {
        Assert.True(CollectorChecks.IsValid(new CollectorOptions { MaxPages = 1000000 }));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_MaxPages_1000001_is_false()
    {
        Assert.False(CollectorChecks.IsValid(new CollectorOptions { MaxPages = 1000001 }));
    }
}
