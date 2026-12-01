using System.Net;
using Inventory.Api;
using Polly.Timeout;

namespace Inventory.Tests;

public sealed class BufferingHandlerTests
{
    [Fact]
    public void New_BufferingHandler_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new BufferingHandler(null!));
    }

    [Fact]
    public async Task A_body_that_stalls_after_the_headers_times_out_the_attempt_and_is_retriedAsync()
    {
        using var handler = new ScriptedHandler(UpstreamAnswers.Stalled(), UpstreamAnswers.Text("{}"));
        using var client = UpstreamClientChecks.Client(handler);
        using var result = await client.GetAsync(UpstreamClientChecks.Root, HttpCompletionOption.ResponseHeadersRead, CancellationToken.None);
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal(2, handler.Used);
    }

    [Fact]
    public async Task A_body_cut_off_after_the_headers_is_retriedAsync()
    {
        using var handler = new ScriptedHandler(UpstreamAnswers.CutOff(), UpstreamAnswers.Text("{}"));
        using var client = UpstreamClientChecks.Client(handler);
        using var result = await client.GetAsync(UpstreamClientChecks.Root, HttpCompletionOption.ResponseHeadersRead, CancellationToken.None);
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal(2, handler.Used);
    }

    [Fact]
    public async Task A_body_over_the_size_limit_is_dropped_and_ends_as_unreachableAsync()
    {
        var body = new string(' ', 4000) + "{}";
        using var handler = new ScriptedHandler(UpstreamAnswers.Text(body), UpstreamAnswers.Text(body), UpstreamAnswers.Text(body));
        using var client = UpstreamClientChecks.Client(handler, 100, 3000, 1000, 2048);
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(UpstreamClientChecks.Root, HttpCompletionOption.ResponseHeadersRead, CancellationToken.None));
        Assert.Equal(3, handler.Used);
    }

    [Fact]
    public async Task A_200_whose_body_stalls_on_every_attempt_ends_as_a_timeoutAsync()
    {
        using var handler = new ScriptedHandler(UpstreamAnswers.Stalled(), UpstreamAnswers.Stalled(), UpstreamAnswers.Stalled());
        using var client = UpstreamClientChecks.Client(handler);
        await Assert.ThrowsAsync<TimeoutRejectedException>(() => client.GetAsync(UpstreamClientChecks.Root, HttpCompletionOption.ResponseHeadersRead, CancellationToken.None));
        Assert.Equal(3, handler.Used);
    }

    [Fact]
    public async Task A_body_of_unknown_length_over_the_size_limit_is_dropped_and_ends_as_unreachableAsync()
    {
        var body = new string(' ', 4000) + "{}";
        using var handler = new ScriptedHandler(UpstreamAnswers.Unsized(body), UpstreamAnswers.Unsized(body), UpstreamAnswers.Unsized(body));
        using var client = UpstreamClientChecks.Client(handler, 100, 3000, 1000, 2048);
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(UpstreamClientChecks.Root, HttpCompletionOption.ResponseHeadersRead, CancellationToken.None));
        Assert.Equal(3, handler.Used);
    }

    [Fact]
    public async Task A_body_cut_off_on_every_attempt_is_unreachableAsync()
    {
        using var handler = new ScriptedHandler(UpstreamAnswers.CutOff(), UpstreamAnswers.CutOff(), UpstreamAnswers.CutOff());
        using var client = UpstreamClientChecks.Client(handler);
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(UpstreamClientChecks.Root, HttpCompletionOption.ResponseHeadersRead, CancellationToken.None));
        Assert.Equal(3, handler.Used);
    }
}
