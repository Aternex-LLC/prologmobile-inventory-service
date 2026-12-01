using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Polly.CircuitBreaker;
using Polly.RateLimiting;
using Polly.Timeout;

namespace Inventory.Api;

internal sealed class RecordsClient : IRecordPageSource
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<RecordsClient> _logger;

    public RecordsClient(HttpClient httpClient, ILogger<RecordsClient>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
        _logger = logger ?? NullLogger<RecordsClient>.Instance;
    }

    public async Task<PageResult> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(page);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, PageRules.MinPageSize);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageSize, PageRules.MaxPageSize);
        try
        {
            using var response = await SendAsync(page, pageSize, cancellationToken);
            return await PageBodyReader.AnswerAsync(response, page, _logger, cancellationToken);
        }
        catch (Exception error) when (UpstreamTransportErrors.IsHandled(error, cancellationToken))
        {
            return new CollectFailed(UpstreamProblems.For(UpstreamTransportErrors.Classify(error)), page, 0, 0, error.GetType().Name);
        }
    }

    private async Task<HttpResponseMessage> SendAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/records?page={page}&pageSize={pageSize}");
        return await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
    }
}
