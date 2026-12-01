using System.ComponentModel.DataAnnotations;
using System.Net;
using Inventory.Api;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Inventory.Tests;

internal static class UpstreamClientChecks
{
    public const string Key = "client-key";

    public static readonly Uri Root = new("", UriKind.Relative);

    public static bool IsValid(UpstreamOptions options) => System.ComponentModel.DataAnnotations.Validator.TryValidateObject(options, new System.ComponentModel.DataAnnotations.ValidationContext(options), null, true) && UpstreamOptionsRules.IsUsableBaseUrl(options) && UpstreamOptionsRules.IsUsableHeader(options) && UpstreamOptionsRules.HasCoherentTimeouts(options);

    public static UpstreamOptions Options(int circuitMinimumThroughput, int totalTimeoutMs, int concurrencyLimit, int maxResponseBytes = 1048576) => new UpstreamOptions { BaseUrl = new Uri("https://upstream.test/"), ApiKey = Key, AttemptTimeoutMs = 50, TotalTimeoutMs = totalTimeoutMs, RetryDelayMs = 1, MaxRetryAttempts = 2, CircuitMinimumThroughput = circuitMinimumThroughput, ConcurrencyLimit = concurrencyLimit, MaxResponseBytes = maxResponseBytes };

    public static HttpClient Client(ScriptedHandler handler, int circuitMinimumThroughput = 100, int totalTimeoutMs = 3000, int concurrencyLimit = 1000, int maxResponseBytes = 1048576, string header = "X-Api-Key", TimeProvider? timeProvider = null, int? fixedRetryDelayMs = null)
    {
        var services = new ServiceCollection();
        var options = Options(circuitMinimumThroughput, totalTimeoutMs, concurrencyLimit, maxResponseBytes);
        options.ApiKeyHeader = header;
        if (fixedRetryDelayMs is int delay)
        {
            options.RetryDelayMs = delay;
            services.PostConfigureAll<HttpStandardResilienceOptions>(resilience => resilience.Retry.UseJitter = false);
        }

        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(options));
        if (timeProvider is not null)
        {
            services.AddSingleton(timeProvider);
        }

        UpstreamClientServices.AddUpstreamClient<IRecordPageSource, RecordsClient>(services).ConfigurePrimaryHttpMessageHandler(() => handler);
        return services.BuildServiceProvider().GetRequiredService<IHttpClientFactory>().CreateClient(typeof(IRecordPageSource).Name);
    }

    public static async Task VerifyRetryDelayAsync(FakeTimeProvider timeProvider, Func<CancellationToken, Task<HttpResponseMessage>> firstAnswer, int? fixedRetryDelayMs = null)
    {
        using var handler = new ScriptedHandler(firstAnswer, UpstreamAnswers.Text("{}"));
        using var client = Client(handler, timeProvider: timeProvider, fixedRetryDelayMs: fixedRetryDelayMs);
        var request = client.GetAsync(UpstreamClientChecks.Root);
        Assert.Equal(1, handler.Used);
        timeProvider.Advance(TimeSpan.FromMilliseconds(999));
        Assert.Equal(1, handler.Used);
        Assert.False(request.IsCompleted);
        timeProvider.Advance(TimeSpan.FromMilliseconds(2));
        using var response = await request.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, handler.Used);
    }

    public static WebApplication App(params string[] overrides)
    {
        var builder = WebApplication.CreateBuilder(["--Upstream:BaseUrl=http://127.0.0.1:9/", "--Upstream:ApiKey=k", .. overrides]);
        UpstreamClientServices.AddUpstreamClient<IRecordPageSource, RecordsClient>(builder.Services);
        return builder.Build();
    }
}
