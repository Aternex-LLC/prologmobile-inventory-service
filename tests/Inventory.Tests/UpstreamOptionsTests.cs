using System.ComponentModel.DataAnnotations;
using Inventory.Api;
using Microsoft.Extensions.Options;

namespace Inventory.Tests;

public sealed class UpstreamOptionsTests
{
    [Fact]
    public void New_UpstreamOptions_MaxResponseBytes_is_1048576()
    {
        Assert.Equal(1048576, new UpstreamOptions().MaxResponseBytes);
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_UpstreamClientChecks_Options_100_3000_1000_is_true()
    {
        Assert.True(UpstreamClientChecks.IsValid(UpstreamClientChecks.Options(100, 3000, 1000)));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_MaxRetryAttempts_11_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", MaxRetryAttempts = 11 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_MaxResponseBytes_100_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", MaxResponseBytes = 100 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_AttemptTimeoutMs_5_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", AttemptTimeoutMs = 5 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/") }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_AttemptTimeoutMs_9_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", AttemptTimeoutMs = 9 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_AttemptTimeoutMs_60001_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", AttemptTimeoutMs = 60001 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_TotalTimeoutMs_99_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", TotalTimeoutMs = 99 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_TotalTimeoutMs_600001_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", TotalTimeoutMs = 600001 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_RetryDelayMs_0_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", RetryDelayMs = 0 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_RetryDelayMs_10001_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", RetryDelayMs = 10001 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_MaxRetryAttempts_0_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", MaxRetryAttempts = 0 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_CircuitMinimumThroughput_1_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", CircuitMinimumThroughput = 1 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_CircuitMinimumThroughput_100001_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", CircuitMinimumThroughput = 100001 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_ConcurrencyLimit_0_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", ConcurrencyLimit = 0 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_ConcurrencyLimit_10001_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", ConcurrencyLimit = 10001 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_MaxResponseBytes_1023_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", MaxResponseBytes = 1023 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_MaxResponseBytes_104857601_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", MaxResponseBytes = 104857601 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_ApiKey_k_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { ApiKey = "k" }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_u_test_ApiKey_k_ApiKeyHeader_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://u.test/"), ApiKey = "k", ApiKeyHeader = "" }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_https_u_test_ApiKey_k_TotalTimeoutMs_100000_AttemptTimeoutMs_10_is_true()
    {
        Assert.True(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("https://u.test/"), ApiKey = "k", TotalTimeoutMs = 100000, AttemptTimeoutMs = 10 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_https_u_test_ApiKey_k_TotalTimeoutMs_100000_AttemptTimeoutMs_60000_is_true()
    {
        Assert.True(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("https://u.test/"), ApiKey = "k", TotalTimeoutMs = 100000, AttemptTimeoutMs = 60000 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_https_u_test_ApiKey_k_AttemptTimeoutMs_50_TotalTimeoutMs_100_is_true()
    {
        Assert.True(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("https://u.test/"), ApiKey = "k", AttemptTimeoutMs = 50, TotalTimeoutMs = 100 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_https_u_test_ApiKey_k_AttemptTimeoutMs_50_TotalTimeoutMs_600000_is_true()
    {
        Assert.True(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("https://u.test/"), ApiKey = "k", AttemptTimeoutMs = 50, TotalTimeoutMs = 600000 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_https_u_test_ApiKey_k_TotalTimeoutMs_100000_RetryDelayMs_1_is_true()
    {
        Assert.True(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("https://u.test/"), ApiKey = "k", TotalTimeoutMs = 100000, RetryDelayMs = 1 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_https_u_test_ApiKey_k_TotalTimeoutMs_100000_RetryDelayMs_10000_is_true()
    {
        Assert.True(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("https://u.test/"), ApiKey = "k", TotalTimeoutMs = 100000, RetryDelayMs = 10000 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_https_u_test_ApiKey_k_TotalTimeoutMs_100000_MaxRetryAttempts_1_is_true()
    {
        Assert.True(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("https://u.test/"), ApiKey = "k", TotalTimeoutMs = 100000, MaxRetryAttempts = 1 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_https_u_test_ApiKey_k_TotalTimeoutMs_100000_MaxRetryAttempts_10_is_true()
    {
        Assert.True(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("https://u.test/"), ApiKey = "k", TotalTimeoutMs = 100000, MaxRetryAttempts = 10 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_https_u_test_ApiKey_k_TotalTimeoutMs_100000_CircuitMinimumThroughput_2_is_true()
    {
        Assert.True(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("https://u.test/"), ApiKey = "k", TotalTimeoutMs = 100000, CircuitMinimumThroughput = 2 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_https_u_test_ApiKey_k_TotalTimeoutMs_100000_CircuitMinimumThroughput_100000_is_true()
    {
        Assert.True(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("https://u.test/"), ApiKey = "k", TotalTimeoutMs = 100000, CircuitMinimumThroughput = 100000 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_https_u_test_ApiKey_k_TotalTimeoutMs_100000_ConcurrencyLimit_1_is_true()
    {
        Assert.True(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("https://u.test/"), ApiKey = "k", TotalTimeoutMs = 100000, ConcurrencyLimit = 1 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_https_u_test_ApiKey_k_TotalTimeoutMs_100000_ConcurrencyLimit_10000_is_true()
    {
        Assert.True(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("https://u.test/"), ApiKey = "k", TotalTimeoutMs = 100000, ConcurrencyLimit = 10000 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_https_u_test_ApiKey_k_TotalTimeoutMs_100000_MaxResponseBytes_1024_is_true()
    {
        Assert.True(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("https://u.test/"), ApiKey = "k", TotalTimeoutMs = 100000, MaxResponseBytes = 1024 }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_https_u_test_ApiKey_k_TotalTimeoutMs_100000_MaxResponseBytes_104857600_is_true()
    {
        Assert.True(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("https://u.test/"), ApiKey = "k", TotalTimeoutMs = 100000, MaxResponseBytes = 104857600 }));
    }
}
