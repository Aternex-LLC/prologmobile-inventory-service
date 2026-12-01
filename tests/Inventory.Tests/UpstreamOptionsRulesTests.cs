using Inventory.Api;

namespace Inventory.Tests;

public sealed class UpstreamOptionsRulesTests
{
    [Fact]
    public void UpstreamOptionsRules_IsUsableBaseUrl_new_UpstreamOptions_BaseUrl_new_Uri_https_api_example_test_is_true()
    {
        Assert.True(UpstreamOptionsRules.IsUsableBaseUrl(new UpstreamOptions { BaseUrl = new Uri("https://api.example.test/") }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableBaseUrl_new_UpstreamOptions_BaseUrl_new_Uri_https_api_example_test_v1_is_true()
    {
        Assert.True(UpstreamOptionsRules.IsUsableBaseUrl(new UpstreamOptions { BaseUrl = new Uri("https://api.example.test/v1/") }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableBaseUrl_new_UpstreamOptions_BaseUrl_new_Uri_https_api_example_test_v1_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableBaseUrl(new UpstreamOptions { BaseUrl = new Uri("https://api.example.test/v1") }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableBaseUrl_new_UpstreamOptions_BaseUrl_new_Uri_relative_UriKind_Relative_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableBaseUrl(new UpstreamOptions { BaseUrl = new Uri("relative/", UriKind.Relative) }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableBaseUrl_new_UpstreamOptions_is_true()
    {
        Assert.True(UpstreamOptionsRules.IsUsableBaseUrl(new UpstreamOptions()));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableHeader_new_UpstreamOptions_ApiKey_k_is_true()
    {
        Assert.True(UpstreamOptionsRules.IsUsableHeader(new UpstreamOptions { ApiKey = "k" }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableHeader_new_UpstreamOptions_ApiKey_caf_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableHeader(new UpstreamOptions { ApiKey = "café" }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableHeader_new_UpstreamOptions_ApiKey_a_tb_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableHeader(new UpstreamOptions { ApiKey = "a\tb" }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableHeader_new_UpstreamOptions_ApiKey_is_true()
    {
        Assert.True(UpstreamOptionsRules.IsUsableHeader(new UpstreamOptions { ApiKey = " !~" }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableHeader_new_UpstreamOptions_is_true()
    {
        Assert.True(UpstreamOptionsRules.IsUsableHeader(new UpstreamOptions()));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableHeader_new_UpstreamOptions_ApiKey_k_ApiKeyHeader_X_Api_Key_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableHeader(new UpstreamOptions { ApiKey = "k", ApiKeyHeader = "X Api Key" }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableHeader_new_UpstreamOptions_ApiKey_k_ApiKeyHeader_Content_Type_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableHeader(new UpstreamOptions { ApiKey = "k", ApiKeyHeader = "Content-Type" }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableHeader_new_UpstreamOptions_ApiKey_a_nb_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableHeader(new UpstreamOptions { ApiKey = "a\nb" }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableHeader_new_UpstreamOptions_ApiKey_abc_ApiKeyHeader_Max_Forwards_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableHeader(new UpstreamOptions { ApiKey = "abc", ApiKeyHeader = "Max-Forwards" }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableHeader_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => UpstreamOptionsRules.IsUsableHeader(null!));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableBaseUrl_new_UpstreamOptions_BaseUrl_new_Uri_file_srv_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableBaseUrl(new UpstreamOptions { BaseUrl = new Uri("file:///srv/") }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableBaseUrl_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => UpstreamOptionsRules.IsUsableBaseUrl(null!));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableBaseUrl_new_UpstreamOptions_BaseUrl_new_Uri_http_127_0_0_1_5191_is_true()
    {
        Assert.True(UpstreamOptionsRules.IsUsableBaseUrl(new UpstreamOptions { BaseUrl = new Uri("http://127.0.0.1:5191/") }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableBaseUrl_new_UpstreamOptions_BaseUrl_new_Uri_http_localhost_5191_is_true()
    {
        Assert.True(UpstreamOptionsRules.IsUsableBaseUrl(new UpstreamOptions { BaseUrl = new Uri("http://localhost:5191/") }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableBaseUrl_new_UpstreamOptions_BaseUrl_new_Uri_http_api_example_test_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableBaseUrl(new UpstreamOptions { BaseUrl = new Uri("http://api.example.test/") }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableBaseUrl_new_UpstreamOptions_BaseUrl_new_Uri_https_user_secret_api_example_test_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableBaseUrl(new UpstreamOptions { BaseUrl = new Uri("https://user:secret@api.example.test/") }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableBaseUrl_new_UpstreamOptions_BaseUrl_new_Uri_https_api_example_test_key_1_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableBaseUrl(new UpstreamOptions { BaseUrl = new Uri("https://api.example.test/?key=1") }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableBaseUrl_new_UpstreamOptions_BaseUrl_new_Uri_https_api_example_test_top_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableBaseUrl(new UpstreamOptions { BaseUrl = new Uri("https://api.example.test/#top") }));
    }

    [Fact]
    public void UpstreamOptionsRules_HasCoherentTimeouts_new_UpstreamOptions_is_true()
    {
        Assert.True(UpstreamOptionsRules.HasCoherentTimeouts(new UpstreamOptions()));
    }

    [Fact]
    public void UpstreamOptionsRules_HasCoherentTimeouts_new_UpstreamOptions_AttemptTimeoutMs_30000_TotalTimeoutMs_30000_is_false()
    {
        Assert.False(UpstreamOptionsRules.HasCoherentTimeouts(new UpstreamOptions { AttemptTimeoutMs = 30000, TotalTimeoutMs = 30000 }));
    }

    [Fact]
    public void UpstreamOptionsRules_HasCoherentTimeouts_new_UpstreamOptions_AttemptTimeoutMs_30001_TotalTimeoutMs_30000_is_false()
    {
        Assert.False(UpstreamOptionsRules.HasCoherentTimeouts(new UpstreamOptions { AttemptTimeoutMs = 30001, TotalTimeoutMs = 30000 }));
    }

    [Fact]
    public void UpstreamOptionsRules_HasCoherentTimeouts_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => UpstreamOptionsRules.HasCoherentTimeouts(null!));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableHeader_new_UpstreamOptions_ApiKey_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableHeader(new UpstreamOptions { ApiKey = "" }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableHeader_new_UpstreamOptions_ApiKey_is_false_2()
    {
        Assert.False(UpstreamOptionsRules.IsUsableHeader(new UpstreamOptions { ApiKey = "   " }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableHeader_new_UpstreamOptions_ApiKey_k_ApiKeyHeader_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableHeader(new UpstreamOptions { ApiKey = "k", ApiKeyHeader = "" }));
    }

    [Fact]
    public void UpstreamOptionsRules_IsUsableHeader_new_UpstreamOptions_ApiKey_k_ApiKeyHeader_Content_Length_is_false()
    {
        Assert.False(UpstreamOptionsRules.IsUsableHeader(new UpstreamOptions { ApiKey = "k", ApiKeyHeader = "Content-Length" }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_https_u_test_ApiKey_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("https://u.test/"), ApiKey = "" }));
    }

    [Fact]
    public void UpstreamClientChecks_IsValid_new_UpstreamOptions_BaseUrl_new_Uri_http_api_example_test_ApiKey_k_is_false()
    {
        Assert.False(UpstreamClientChecks.IsValid(new UpstreamOptions { BaseUrl = new Uri("http://api.example.test/"), ApiKey = "k" }));
    }
}
