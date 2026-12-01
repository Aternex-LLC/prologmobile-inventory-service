using System.ComponentModel.DataAnnotations;
using System.Net;
using Inventory.Tests;

namespace Inventory.Tests;

public sealed class HostChecksHttpTests
{
    [Fact]
    public async Task Top_level_program_host_contracts_are_tested_by_the_componentAsync()
    {
        await using var app = HostChecks.Create("--Host:RequestsPerMinute=1");
        await app.StartAsync();
        using var first = await HostChecks.GetAsync(app, "/limited");
        using var refused = await HostChecks.GetAsync(app, "/limited");
        using var health = await HostChecks.GetAsync(app, "/health");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.True(first.Headers.Server.SingleOrDefault() is null);
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Equal("application/problem+json", refused.Content.Headers.ContentType!.MediaType);
        Assert.Equal("{\"title\":\"Too many requests\",\"status\":429,\"problem\":\"RateLimited\"}", await refused.Content.ReadAsStringAsync());
        Assert.True(refused.Headers.RetryAfter!.Delta!.Value > TimeSpan.Zero);
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }

    [Fact]
    public async Task Invalid_rate_options_are_rejected_at_startupAsync()
    {
        await using var app = HostChecks.Create("--Host:RequestsPerMinute=0");
        await Assert.ThrowsAsync<OptionsValidationException>(() => app.StartAsync());
    }
}
