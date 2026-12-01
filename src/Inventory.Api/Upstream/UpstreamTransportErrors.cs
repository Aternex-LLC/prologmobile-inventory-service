using Polly.CircuitBreaker;
using Polly.RateLimiting;
using Polly.Timeout;

namespace Inventory.Api;

internal static class UpstreamTransportErrors
{
    public static bool IsHandled(Exception error, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(error);
        return error is HttpRequestException or BrokenCircuitException or TimeoutRejectedException or RateLimiterRejectedException || error is OperationCanceledException && !cancellationToken.IsCancellationRequested;
    }

    public static UpstreamFailure Classify(Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return error switch
        {
            HttpRequestException or BrokenCircuitException => UpstreamFailure.Unreachable,
            TimeoutRejectedException or OperationCanceledException => UpstreamFailure.TimedOut,
            RateLimiterRejectedException => UpstreamFailure.Saturated,
            _ => throw new ArgumentException("Unhandled transport exception.", nameof(error)),
        };
    }
}
