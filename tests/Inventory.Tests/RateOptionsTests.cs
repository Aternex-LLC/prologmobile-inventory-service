using System.ComponentModel.DataAnnotations;
using Inventory.Api;

namespace Inventory.Tests;

public sealed class RateOptionsTests
{
    [Fact]
    public void New_RateOptions_RequestsPerMinute_is_60()
    {
        Assert.Equal(60, new RateOptions().RequestsPerMinute);
    }

    [Fact]
    public void HostChecks_IsValid_new_RateOptions_is_true()
    {
        Assert.True(HostChecks.IsValid(new RateOptions()));
    }

    [Fact]
    public void HostChecks_IsValid_new_RateOptions_RequestsPerMinute_1_is_true()
    {
        Assert.True(HostChecks.IsValid(new RateOptions { RequestsPerMinute = 1 }));
    }

    [Fact]
    public void HostChecks_IsValid_new_RateOptions_RequestsPerMinute_0_is_false()
    {
        Assert.False(HostChecks.IsValid(new RateOptions { RequestsPerMinute = 0 }));
    }

    [Fact]
    public void HostChecks_IsValid_new_RateOptions_RequestsPerMinute_100000_is_true()
    {
        Assert.True(HostChecks.IsValid(new RateOptions { RequestsPerMinute = 100000 }));
    }

    [Fact]
    public void HostChecks_IsValid_new_RateOptions_RequestsPerMinute_100001_is_false()
    {
        Assert.False(HostChecks.IsValid(new RateOptions { RequestsPerMinute = 100001 }));
    }
}
