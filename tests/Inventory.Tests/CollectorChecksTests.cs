using Inventory.Api;
using Inventory.Tests;

namespace Inventory.Tests;

public sealed class CollectorChecksTests
{
    [Fact]
    public void CollectorChecks_IsValid_null_is_false()
    {
        Assert.False(CollectorChecks.IsValid(null!));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_PageSize_1_MaxPages_1000000_is_true()
    {
        Assert.True(CollectorChecks.IsValid(new CollectorOptions { PageSize = 1, MaxPages = 1000000 }));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_PageSize_26_MaxPages_0_is_false()
    {
        Assert.False(CollectorChecks.IsValid(new CollectorOptions { PageSize = 26, MaxPages = 0 }));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_PageSize_0_MaxPages_1_is_false()
    {
        Assert.False(CollectorChecks.IsValid(new CollectorOptions { PageSize = 0, MaxPages = 1 }));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_PageSize_1_MaxPages_1_is_true()
    {
        Assert.True(CollectorChecks.IsValid(new CollectorOptions { PageSize = 1, MaxPages = 1 }));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_PageSize_25_MaxPages_1_is_true()
    {
        Assert.True(CollectorChecks.IsValid(new CollectorOptions { PageSize = 25, MaxPages = 1 }));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_PageSize_26_MaxPages_1_is_false()
    {
        Assert.False(CollectorChecks.IsValid(new CollectorOptions { PageSize = 26, MaxPages = 1 }));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_PageSize_1_MaxPages_0_is_false()
    {
        Assert.False(CollectorChecks.IsValid(new CollectorOptions { PageSize = 1, MaxPages = 0 }));
    }

    [Fact]
    public void CollectorChecks_IsValid_new_CollectorOptions_PageSize_1_MaxPages_1000001_is_false()
    {
        Assert.False(CollectorChecks.IsValid(new CollectorOptions { PageSize = 1, MaxPages = 1000001 }));
    }
}
