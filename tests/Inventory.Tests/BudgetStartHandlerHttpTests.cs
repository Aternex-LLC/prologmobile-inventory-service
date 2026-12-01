using Inventory.Api;

namespace Inventory.Tests;

public sealed class BudgetStartHandlerHttpTests
{
    [Fact]
    public async Task A_missing_api_key_stops_the_service_at_startAsync()
    {
        var app = UpstreamClientChecks.App("--Upstream:ApiKey=");
        await Assert.ThrowsAsync<AggregateException>(() => app.StartAsync());
        await app.DisposeAsync();
    }

    [Fact]
    public async Task A_base_url_without_a_trailing_slash_stops_the_service_at_startAsync()
    {
        var app = UpstreamClientChecks.App("--Upstream:BaseUrl=http://127.0.0.1:9/api");
        Assert.True((await Record.ExceptionAsync(() => app.StartAsync())).ToString().Contains("Upstream:BaseUrl must be an https URI ending in /", StringComparison.Ordinal));
        await app.DisposeAsync();
    }

    [Fact]
    public async Task An_api_key_header_that_is_not_a_header_name_stops_the_service_at_startAsync()
    {
        var app = UpstreamClientChecks.App("--Upstream:ApiKeyHeader=Bad Header");
        Assert.True((await Record.ExceptionAsync(() => app.StartAsync())).ToString().Contains("Upstream:ApiKeyHeader must be a request header name", StringComparison.Ordinal));
        await app.DisposeAsync();
    }

    [Fact]
    public async Task An_attempt_timeout_above_the_total_timeout_stops_the_service_at_startAsync()
    {
        var app = UpstreamClientChecks.App("--Upstream:AttemptTimeoutMs=40000");
        Assert.True((await Record.ExceptionAsync(() => app.StartAsync())).ToString().Contains("Upstream:AttemptTimeoutMs must be below Upstream:TotalTimeoutMs", StringComparison.Ordinal));
        await app.DisposeAsync();
    }
}
