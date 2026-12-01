using System.Net;
using Inventory.Api;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Polly.Timeout;

namespace Inventory.Tests;

public sealed class BudgetStartHandlerTests
{
    [Fact]
    public async Task A_typed_client_resolves_with_the_configured_addressAsync()
    {
        var app = UpstreamClientChecks.App();
        Assert.True(app.Services.GetRequiredService<IRecordPageSource>() is RecordsClient);
        var client = app.Services.GetRequiredService<IHttpClientFactory>().CreateClient(typeof(IRecordPageSource).Name);
        Assert.Equal(new Uri("http://127.0.0.1:9/"), client.BaseAddress);
        Assert.Equal(Timeout.InfiniteTimeSpan, client.Timeout);
        await app.DisposeAsync();
    }

    [Fact]
    public async Task The_primary_handler_neither_follows_redirects_nor_keeps_cookiesAsync()
    {
        await using var app = UpstreamClientChecks.App();
        HttpMessageHandler current = app.Services.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(typeof(IRecordPageSource).Name);
        while (current is DelegatingHandler outer)
        {
            current = outer.InnerHandler!;
        }

        Assert.True(current is SocketsHttpHandler { AllowAutoRedirect: false, UseCookies: false });
    }

    [Fact]
    public async Task Every_request_carries_the_configured_api_key_headerAsync()
    {
        using var handler = new ScriptedHandler(UpstreamAnswers.Text("{}"));
        using var client = UpstreamClientChecks.Client(handler, 100, 3000, 1000, 1048576, "X-Custom-Key");
        using var response = await client.GetAsync(UpstreamClientChecks.Root);
        Assert.Equal(UpstreamClientChecks.Key, handler.Requests[0].Headers.GetValues("X-Custom-Key").Single());
    }

    [Fact]
    public async Task A_201_body_over_the_size_limit_is_droppedAsync()
    {
        var body = new string('x', 2049);
        using var handler = new ScriptedHandler(UpstreamAnswers.StatusText(HttpStatusCode.Created, body), UpstreamAnswers.StatusText(HttpStatusCode.Created, body), UpstreamAnswers.StatusText(HttpStatusCode.Created, body));
        using var client = UpstreamClientChecks.Client(handler, 100, 3000, 1000, 2048);
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(UpstreamClientChecks.Root));
    }

    [Fact]
    public async Task A_dropped_oversized_body_is_disposedAsync()
    {
        var contents = new[] { new TrackedContent(new string('x', 2049)), new TrackedContent(new string('x', 2049)), new TrackedContent(new string('x', 2049)) };
        using var handler = new ScriptedHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = contents[0] }), _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = contents[1] }), _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = contents[2] }));
        using var client = UpstreamClientChecks.Client(handler, 100, 3000, 1000, 2048);
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(UpstreamClientChecks.Root));
        Assert.True(handler.Used > 0);
        Assert.True(contents.Take(handler.Used).All(content => content.Disposed));
    }

    [Fact]
    public async Task A_body_exactly_at_the_size_limit_is_returnedAsync()
    {
        using var handler = new ScriptedHandler(UpstreamAnswers.Text(new string('x', 2048)));
        using var client = UpstreamClientChecks.Client(handler, 100, 3000, 1000, 2048);
        using var response = await client.GetAsync(UpstreamClientChecks.Root);
        Assert.Equal(2048, (await response.Content.ReadAsStringAsync()).Length);
    }

    [Fact]
    public async Task An_unsized_200_body_one_byte_over_the_size_limit_is_droppedAsync()
    {
        var body = new string('x', 2049);
        using var handler = new ScriptedHandler(UpstreamAnswers.Unsized(body), UpstreamAnswers.Unsized(body), UpstreamAnswers.Unsized(body));
        using var client = UpstreamClientChecks.Client(handler, maxResponseBytes: 2048);
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(UpstreamClientChecks.Root, HttpCompletionOption.ResponseHeadersRead, CancellationToken.None));
        Assert.Equal(3, handler.Used);
    }

    [Fact]
    public async Task A_408_is_retried_and_the_next_response_is_returnedAsync()
    {
        using var handler = new ScriptedHandler(UpstreamAnswers.StatusText(HttpStatusCode.RequestTimeout, "timed out"), UpstreamAnswers.Text("second response"));
        using var client = UpstreamClientChecks.Client(handler);
        using var response = await client.GetAsync(UpstreamClientChecks.Root);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("second response", (await response.Content.ReadAsStringAsync()));
        Assert.Equal(2, handler.Used);
    }

    [Fact]
    public async Task A_201_stalled_body_obeys_the_attempt_timeout_with_default_completionAsync()
    {
        using var handler = new ScriptedHandler(UpstreamAnswers.StalledStatus(HttpStatusCode.Created), UpstreamAnswers.StalledStatus(HttpStatusCode.Created), UpstreamAnswers.StalledStatus(HttpStatusCode.Created));
        using var client = UpstreamClientChecks.Client(handler);
        await Assert.ThrowsAsync<TimeoutRejectedException>(() => client.GetAsync(UpstreamClientChecks.Root, CancellationToken.None));
    }

    [Fact]
    public async Task A_206_body_over_the_size_limit_is_droppedAsync()
    {
        var body = new string('x', 2049);
        using var handler = new ScriptedHandler(UpstreamAnswers.StatusText(HttpStatusCode.PartialContent, body), UpstreamAnswers.StatusText(HttpStatusCode.PartialContent, body), UpstreamAnswers.StatusText(HttpStatusCode.PartialContent, body));
        using var client = UpstreamClientChecks.Client(handler, 100, 3000, 1000, 2048);
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(UpstreamClientChecks.Root));
    }

    [Fact]
    public async Task A_401_stalled_body_obeys_the_attempt_timeoutAsync()
    {
        using var handler = new ScriptedHandler(UpstreamAnswers.StalledStatus(HttpStatusCode.Unauthorized), UpstreamAnswers.StalledStatus(HttpStatusCode.Unauthorized), UpstreamAnswers.StalledStatus(HttpStatusCode.Unauthorized));
        using var client = UpstreamClientChecks.Client(handler);
        await Assert.ThrowsAsync<TimeoutRejectedException>(() => client.GetAsync(UpstreamClientChecks.Root));
    }

    [Fact]
    public async Task Caller_cancellation_while_the_body_stalls_is_not_retriedAsync()
    {
        var bodyStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var handler = new ScriptedHandler(UpstreamAnswers.Stalled(bodyStarted));
        using var client = UpstreamClientChecks.Client(handler, timeProvider: new FakeTimeProvider());
        using var cancel = new CancellationTokenSource();
        var request = client.GetAsync(UpstreamClientChecks.Root, cancel.Token);
        await bodyStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await cancel.CancelAsync();
        var error = await Record.ExceptionAsync(() => request.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.True(error is OperationCanceledException);
        Assert.Equal(1, handler.Used);
    }

    [Fact]
    public async Task A_request_that_never_succeeds_ends_at_the_total_timeoutAsync()
    {
        using var handler = new ScriptedHandler(UpstreamAnswers.Stalled(), UpstreamAnswers.Stalled(), UpstreamAnswers.Stalled());
        using var client = UpstreamClientChecks.Client(handler, 100, 100);
        await Assert.ThrowsAsync<TimeoutRejectedException>(() => client.GetAsync(UpstreamClientChecks.Root));
    }

    [Fact]
    public void Budget_checks_accept_missing_request_and_max_delay()
    {
        var timeProvider = new FakeTimeProvider();
        var options = UpstreamClientChecks.Options(100, 1000, 1000);
        Assert.False(UpstreamClientServices.ExceedsBudget(TimeSpan.FromMilliseconds(1), null, null, options, timeProvider));
        Assert.False(UpstreamClientServices.ExceedsBudget(null, null, null, options, timeProvider));
    }

    [Fact]
    public void A_wait_equal_to_the_remaining_budget_is_allowed_and_one_tick_more_is_not()
    {
        var timeProvider = new FakeTimeProvider();
        var options = UpstreamClientChecks.Options(100, 1000, 1000);
        using var request = new HttpRequestMessage();
        request.Options.Set(BudgetStartHandler.StartKey, timeProvider.GetTimestamp());
        Assert.False(UpstreamClientServices.ExceedsBudget(TimeSpan.FromMilliseconds(1000), request, null, options, timeProvider));
        Assert.True(UpstreamClientServices.ExceedsBudget(TimeSpan.FromMilliseconds(1000) + TimeSpan.FromTicks(1), request, null, options, timeProvider));
    }

    [Fact]
    public async Task A_503_retry_after_exceeding_remaining_time_returns_immediatelyAsync()
    {
        var timeProvider = new FakeTimeProvider();
        var retryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromMilliseconds(981));
        using var handler = new ScriptedHandler(UpstreamRetryAnswers.DelayedUnavailable(timeProvider, retryAfter));
        using var client = UpstreamClientChecks.Client(handler, totalTimeoutMs: 1000, timeProvider: timeProvider);
        using var response = await client.GetAsync(UpstreamClientChecks.Root).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(1, handler.Used);
    }

    [Fact]
    public async Task Retry_after_just_inside_remaining_budget_is_waitedAsync()
    {
        var timeProvider = new FakeTimeProvider();
        var retryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromMilliseconds(1000));
        using var handler = new ScriptedHandler(UpstreamRetryAnswers.Throttled(retryAfter), UpstreamAnswers.Text("{}"));
        using var client = UpstreamClientChecks.Client(handler, totalTimeoutMs: 1001, timeProvider: timeProvider);
        var request = client.GetAsync(UpstreamClientChecks.Root);
        timeProvider.Advance(TimeSpan.FromMilliseconds(999));
        Assert.False(request.IsCompleted);
        Assert.Equal(1, handler.Used);
        timeProvider.Advance(TimeSpan.FromMilliseconds(1));
        using var response = await request.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, handler.Used);
    }

    [Fact]
    public async Task Retry_after_just_outside_remaining_budget_returns_the_responseAsync()
    {
        var timeProvider = new FakeTimeProvider();
        var retryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromMilliseconds(1001));
        using var handler = new ScriptedHandler(UpstreamRetryAnswers.Throttled(retryAfter));
        using var client = UpstreamClientChecks.Client(handler, totalTimeoutMs: 1000, timeProvider: timeProvider);
        using var response = await client.GetAsync(UpstreamClientChecks.Root).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal(1, handler.Used);
    }

    [Fact]
    public async Task A_retry_after_delta_delays_the_second_attemptAsync()
    {
        var timeProvider = new FakeTimeProvider();
        var retryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(1));
        await UpstreamClientChecks.VerifyRetryDelayAsync(timeProvider, UpstreamRetryAnswers.Throttled(retryAfter));
    }

    [Fact]
    public async Task A_retry_after_date_uses_the_registered_clockAsync()
    {
        var timeProvider = new FakeTimeProvider();
        var retryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(timeProvider.GetUtcNow().AddSeconds(1));
        await UpstreamClientChecks.VerifyRetryDelayAsync(timeProvider, UpstreamRetryAnswers.Throttled(retryAfter));
    }

    [Fact]
    public async Task A_past_retry_after_date_retries_immediatelyAsync()
    {
        var timeProvider = new FakeTimeProvider();
        var retryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(timeProvider.GetUtcNow().AddSeconds(-1));
        using var handler = new ScriptedHandler(UpstreamRetryAnswers.Throttled(retryAfter), UpstreamAnswers.Text("{}"));
        using var client = UpstreamClientChecks.Client(handler, timeProvider: timeProvider);
        using var response = await client.GetAsync(UpstreamClientChecks.Root).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, handler.Used);
    }

    [Fact]
    public async Task The_configured_retry_delay_uses_the_registered_clockAsync()
    {
        var timeProvider = new FakeTimeProvider();
        await UpstreamClientChecks.VerifyRetryDelayAsync(timeProvider, UpstreamAnswers.StatusText(HttpStatusCode.ServiceUnavailable, ""), fixedRetryDelayMs: 1000);
    }

    [Fact]
    public void Resilience_options_can_be_configured_without_a_registered_clock()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(UpstreamClientChecks.Options(100, 3000, 1000)));
        using var provider = services.BuildServiceProvider();
        var resilience = new Microsoft.Extensions.Http.Resilience.HttpStandardResilienceOptions();
        UpstreamClientServices.Resilience(resilience, provider);
        Assert.Equal(TimeSpan.FromMilliseconds(1), resilience.Retry.Delay);
    }
}
