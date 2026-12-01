using System.Net.Http.Json;

namespace Examples.Services;

public sealed class CatalogClient
{
    private readonly HttpClient _httpClient;

    public CatalogClient(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<string>> GetSkusAsync(string category, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        using var skusResponse = await _httpClient.GetAsync(new Uri($"api/categories/{category}/skus", UriKind.Relative), cancellationToken);
        skusResponse.EnsureSuccessStatusCode();
        var skus = await skusResponse.Content.ReadFromJsonAsync<string[]>(cancellationToken);
        return skus ?? [];
    }

    public async Task RenameAsync(string sku, string name, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.PostAsJsonAsync(new Uri($"api/skus/{sku}/name", UriKind.Relative), new { name }, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<string> ReplaceAsync(string sku, string name, CancellationToken cancellationToken)
    {
        using var updatedResponse = await _httpClient.PutAsJsonAsync(new Uri($"api/skus/{sku}", UriKind.Relative), new { name }, cancellationToken);
        updatedResponse.EnsureSuccessStatusCode();
        var updated = await updatedResponse.Content.ReadFromJsonAsync<string>(cancellationToken);
        return updated ?? sku;
    }

    public async Task DeleteAsync(string sku, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.DeleteAsync(new Uri($"api/skus/{sku}", UriKind.Relative), cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
