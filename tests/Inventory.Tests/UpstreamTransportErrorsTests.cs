using Inventory.Api;
using Polly.CircuitBreaker;
using Polly.RateLimiting;
using Polly.Timeout;

namespace Inventory.Tests;

public sealed class UpstreamTransportErrorsTests
{
    [Fact]
    public void UpstreamTransportErrors_IsHandled_null_CancellationToken_None_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => UpstreamTransportErrors.IsHandled(null!, CancellationToken.None));
    }

    [Fact]
    public void UpstreamTransportErrors_Classify_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => UpstreamTransportErrors.Classify(null!));
    }

    [Fact]
    public void UpstreamTransportErrors_Classify_new_InvalidOperationException_throws_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => UpstreamTransportErrors.Classify(new InvalidOperationException()));
    }

    [Fact]
    public void Transport_errors_are_classified_without_http()
    {
        Assert.Equal(UpstreamFailure.Unreachable, UpstreamTransportErrors.Classify(new HttpRequestException()));
        Assert.Equal(UpstreamFailure.Unreachable, UpstreamTransportErrors.Classify(new Polly.CircuitBreaker.BrokenCircuitException()));
        Assert.Equal(UpstreamFailure.TimedOut, UpstreamTransportErrors.Classify(new TimeoutRejectedException()));
        Assert.Equal(UpstreamFailure.TimedOut, UpstreamTransportErrors.Classify(new TaskCanceledException()));
        Assert.Equal(UpstreamFailure.Saturated, UpstreamTransportErrors.Classify(new Polly.RateLimiting.RateLimiterRejectedException()));
    }

    [Fact]
    public void Only_transport_failures_and_unrequested_cancellations_are_handled()
    {
        Assert.True(UpstreamTransportErrors.IsHandled(new HttpRequestException(), CancellationToken.None));
        Assert.True(UpstreamTransportErrors.IsHandled(new Polly.CircuitBreaker.BrokenCircuitException(), CancellationToken.None));
        Assert.True(UpstreamTransportErrors.IsHandled(new TimeoutRejectedException(), CancellationToken.None));
        Assert.True(UpstreamTransportErrors.IsHandled(new Polly.RateLimiting.RateLimiterRejectedException(), CancellationToken.None));
        Assert.True(UpstreamTransportErrors.IsHandled(new TaskCanceledException(), CancellationToken.None));
        Assert.False(UpstreamTransportErrors.IsHandled(new TaskCanceledException(), new CancellationToken(true)));
        Assert.False(UpstreamTransportErrors.IsHandled(new InvalidOperationException(), CancellationToken.None));
    }
}
