using System.Net;

namespace Inventory.Tests;

internal static class UpstreamAnswers
{
    public static Func<CancellationToken, Task<HttpResponseMessage>> Stalled(TaskCompletionSource? bodyStarted = null) => token => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StalledContent(bodyStarted) });

    public static Func<CancellationToken, Task<HttpResponseMessage>> StalledStatus(HttpStatusCode status) => token => Task.FromResult(new HttpResponseMessage(status) { Content = new StalledContent() });

    public static Func<CancellationToken, Task<HttpResponseMessage>> CutOff() => token => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new CutOffContent() });

    public static Func<CancellationToken, Task<HttpResponseMessage>> Unsized(string body) => token => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new UnsizedContent(body) });

    public static Func<CancellationToken, Task<HttpResponseMessage>> Text(string body) => token => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });

    public static Func<CancellationToken, Task<HttpResponseMessage>> StatusText(HttpStatusCode status, string body) => token => Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
}
