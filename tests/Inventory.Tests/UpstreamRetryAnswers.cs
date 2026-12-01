using System.Net;
using Microsoft.Extensions.Time.Testing;

namespace Inventory.Tests;

internal static class UpstreamRetryAnswers
{
    public static Func<CancellationToken, Task<HttpResponseMessage>> Throttled(System.Net.Http.Headers.RetryConditionHeaderValue retryAfter)
    {
        return token =>
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Content = new StringContent(""), Headers = { RetryAfter = retryAfter } });
        };
    }

    public static Func<CancellationToken, Task<HttpResponseMessage>> DelayedUnavailable(FakeTimeProvider timeProvider, System.Net.Http.Headers.RetryConditionHeaderValue retryAfter)
    {
        return token =>
        {
            timeProvider.Advance(TimeSpan.FromMilliseconds(20));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { Headers = { RetryAfter = retryAfter } });
        };
    }
}
