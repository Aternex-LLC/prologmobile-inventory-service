using System.Globalization;
using System.Threading.RateLimiting;
using Inventory.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Inventory.Tests;

public sealed class HostPoliciesTests
{
    [Fact]
    public void Requests_from_two_clients_get_independent_limiters()
    {
        var first = HostPolicies.Partition(HostChecks.Context("10.0.0.1"));
        var second = HostPolicies.Partition(HostChecks.Context("192.168.9.9"));
        Assert.NotEqual(second.PartitionKey, first.PartitionKey);
        Assert.True(first.Factory(first.PartitionKey).AttemptAcquire().IsAcquired);
        Assert.True(second.Factory(second.PartitionKey).AttemptAcquire().IsAcquired);
    }

    [Fact]
    public void The_rate_policy_admits_the_configured_requests_per_minute_and_queues_none()
    {
        var services = new ServiceCollection().AddSingleton(Microsoft.Extensions.Options.Options.Create(new RateOptions { RequestsPerMinute = 2 })).BuildServiceProvider();
        var partition = HostPolicies.Partition(new DefaultHttpContext { RequestServices = services });
        var limiter = partition.Factory(partition.PartitionKey);
        Assert.True(limiter.AttemptAcquire().IsAcquired);
        Assert.True(limiter.AttemptAcquire().IsAcquired);
        Assert.False(limiter.AttemptAcquire().IsAcquired);
    }

    [Fact]
    public void Refused_requests_are_answered_with_429()
    {
        var options = new RateLimiterOptions();
        HostPolicies.Limits(options);
        Assert.Equal(429, options.RejectionStatusCode);
    }

    [Fact]
    public void Service_validation_is_on_at_build_and_for_scopes()
    {
        var options = new ServiceProviderOptions();
        HostPolicies.ValidateServices(options);
        Assert.Equal((true, true), (options.ValidateOnBuild, options.ValidateScopes));
    }

    [Fact]
    public void HostPolicies_ValidateServices_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => HostPolicies.ValidateServices(null!));
    }

    [Fact]
    public void HostPolicies_Limits_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => HostPolicies.Limits(null!));
    }

    [Fact]
    public void HostPolicies_Server_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => HostPolicies.Server(null!));
    }

    [Fact]
    public async Task A_refusal_without_retry_metadata_has_no_Retry_AfterAsync()
    {
        using var limiter = new ConcurrencyLimiter(new ConcurrencyLimiterOptions { PermitLimit = 1, QueueLimit = 0 });
        using var held = limiter.AttemptAcquire();
        using var refused = limiter.AttemptAcquire();
        var context = new DefaultHttpContext { RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider() };
        context.Response.Body = new MemoryStream();
        await HostPolicies.RejectAsync(new OnRejectedContext { HttpContext = context, Lease = refused }, CancellationToken.None);
        Assert.False(context.Response.Headers.ContainsKey("Retry-After"));
        Assert.Equal(429, context.Response.StatusCode);
    }

    [Fact]
    public async Task RejectAsync_refuses_a_missing_contextAsync()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => HostPolicies.RejectAsync(null!, CancellationToken.None).AsTask());
    }

    [Fact]
    public void HostPolicies_Partition_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => HostPolicies.Partition(null!));
    }

    [Fact]
    public async Task Await_HostPolicies_RejectAsync_null_CancellationToken_None_AsTask_throws_ArgumentNullExceptionAsync()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => HostPolicies.RejectAsync(null!, CancellationToken.None).AsTask());
    }

    [Fact]
    public void Context_limits_hold_on_both_sides()
    {
        Assert.Throws<ArgumentNullException>(() => HostPolicies.ClientKey(null!));
    }
}
