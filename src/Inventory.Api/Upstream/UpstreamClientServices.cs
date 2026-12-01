using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;

namespace Inventory.Api;

internal static class UpstreamClientServices
{
    public static IHttpClientBuilder AddUpstreamClient<TClient, TImplementation>(IServiceCollection services)
        where TClient : class
        where TImplementation : class, TClient
    {
        services.AddOptions<UpstreamOptions>().BindConfiguration(UpstreamOptions.SectionName).ValidateDataAnnotations().Validate(UpstreamOptionsRules.IsUsableBaseUrl, "Upstream:BaseUrl must be an https URI ending in / (plain http only for this machine), with no user, query or fragment").Validate(UpstreamOptionsRules.IsUsableHeader, "Upstream:ApiKeyHeader must be a request header name and Upstream:ApiKey a single line").Validate(UpstreamOptionsRules.HasCoherentTimeouts, "Upstream:AttemptTimeoutMs must be below Upstream:TotalTimeoutMs").ValidateOnStart();
        services.TryAddSingleton<TimeProvider>(TimeProvider.System);
        var client = services.AddHttpClient<TClient, TImplementation>(Configure);
        client.ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false });
        services.AddTransient<BudgetStartHandler>();
        client.AddHttpMessageHandler<BudgetStartHandler>();
        client.AddStandardResilienceHandler().Configure(Resilience);
        services.AddTransient<BufferingHandler>();
        client.AddHttpMessageHandler<BufferingHandler>();
        return client;
    }

    public static void Configure(IServiceProvider services, HttpClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        var options = services.GetRequiredService<IOptions<UpstreamOptions>>().Value;
        client.BaseAddress = options.BaseUrl;
        client.DefaultRequestHeaders.Add(options.ApiKeyHeader, options.ApiKey);
        client.Timeout = Timeout.InfiniteTimeSpan;
    }

    public static void Resilience(HttpStandardResilienceOptions resilience, IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(resilience);
        var options = services.GetRequiredService<IOptions<UpstreamOptions>>().Value;
        resilience.AttemptTimeout.Timeout = TimeSpan.FromMilliseconds(options.AttemptTimeoutMs);
        resilience.TotalRequestTimeout.Timeout = TimeSpan.FromMilliseconds(options.TotalTimeoutMs);
        resilience.Retry.MaxRetryAttempts = options.MaxRetryAttempts;
        resilience.Retry.Delay = TimeSpan.FromMilliseconds(options.RetryDelayMs);
        resilience.Retry.MaxDelay = TimeSpan.FromMilliseconds(options.TotalTimeoutMs);
        var timeProvider = services.GetService<TimeProvider>() ?? TimeProvider.System;
        ConfigureRetryBudget(resilience, options, timeProvider);
        resilience.Retry.DelayGenerator = args => new ValueTask<TimeSpan?>(RetryAfterDelay(args.Outcome.Result, timeProvider));
        resilience.CircuitBreaker.SamplingDuration = TimeSpan.FromMilliseconds(Math.Max(30000, 2 * options.AttemptTimeoutMs));
        resilience.CircuitBreaker.MinimumThroughput = options.CircuitMinimumThroughput;
        resilience.RateLimiter.DefaultRateLimiterOptions.PermitLimit = options.ConcurrencyLimit;
    }

    private static void ConfigureRetryBudget(HttpStandardResilienceOptions resilience, UpstreamOptions options, TimeProvider timeProvider)
    {
        var shouldHandle = resilience.Retry.ShouldHandle;
        resilience.Retry.ShouldHandle = async args =>
        {
            var delay = RetryAfterDelay(args.Outcome.Result, timeProvider);
            var request = args.Outcome.Result?.RequestMessage;
            if (ExceedsBudget(delay, request, resilience.Retry.MaxDelay, options, timeProvider))
            {
                return false;
            }

            return await shouldHandle(args);
        };
    }

    public static bool ExceedsBudget(TimeSpan? delay, HttpRequestMessage? request, TimeSpan? maxDelay, UpstreamOptions options, TimeProvider timeProvider)
    {
        if (delay is not TimeSpan wait)
        {
            return false;
        }

        if (maxDelay is TimeSpan max && wait > max)
        {
            return true;
        }

        return ExceedsRemaining(wait, request, options, timeProvider);
    }

    private static bool ExceedsRemaining(TimeSpan wait, HttpRequestMessage? request, UpstreamOptions options, TimeProvider timeProvider) => request is not null && request.Options.TryGetValue(BudgetStartHandler.StartKey, out long start) && wait > TimeSpan.FromMilliseconds(options.TotalTimeoutMs) - timeProvider.GetElapsedTime(start);

    private static TimeSpan? RetryAfterDelay(HttpResponseMessage? response, TimeProvider timeProvider)
    {
        var retryAfter = response?.Headers.RetryAfter;
        if (retryAfter is { Date: { } date })
        {
            var delay = date - timeProvider.GetUtcNow();
            return TimeSpan.FromTicks(Math.Max(0, delay.Ticks));
        }

        return retryAfter?.Delta;
    }
}
