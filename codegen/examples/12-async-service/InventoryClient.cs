using System.Net.Http.Json;
using Examples.Exceptions;
using Examples.Interfaces;
using Examples.Records;

namespace Examples.Services;

public sealed class InventoryClient : IInventorySource
{
    private readonly HttpClient _httpClient;

    public InventoryClient(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
    }

    public string Name => "inventory";

    public async Task<IReadOnlyList<InventoryLine>> GetLinesAsync(int page, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.GetAsync(new Uri($"api/lines?page={page}", UriKind.Relative), cancellationToken);
            response.EnsureSuccessStatusCode();
            var lines = await response.Content.ReadFromJsonAsync<InventoryLine[]>(cancellationToken);
            return lines ?? [];
        }
        catch (HttpRequestException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new InventoryUnavailableException(exception);
        }
    }
}
