using System.Net;
using System.Net.Http.Json;
using System.Text;
using Inventory.Api;

namespace Inventory.Tests;

internal static class Answers
{
    public static Func<CancellationToken, Task<HttpResponseMessage>> Json(RecordPage page) => token => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(page) });

    public static Func<CancellationToken, Task<HttpResponseMessage>> JsonText(string body) => token => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });

    public static Func<CancellationToken, Task<HttpResponseMessage>> Status(HttpStatusCode status) => token => Task.FromResult(new HttpResponseMessage(status));

    public static Func<CancellationToken, Task<HttpResponseMessage>> Fail() => token => Task.FromException<HttpResponseMessage>(new HttpRequestException("connection refused"));

    public static Func<CancellationToken, Task<HttpResponseMessage>> Hang() => HangAsync;

    private static async Task<HttpResponseMessage> HangAsync(CancellationToken token)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(10));
        await Task.Delay(Timeout.InfiniteTimeSpan, deadline.Token);
        throw new InvalidOperationException("The delay unexpectedly completed.");
    }
}
