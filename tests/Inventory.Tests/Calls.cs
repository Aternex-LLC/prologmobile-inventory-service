using System.Net;
using Inventory.Api;

namespace Inventory.Tests;

internal static class Calls
{
    public static async Task<HttpResponseMessage> MockGetAsync(Servers mock, string query, string? key = Servers.MockKey, string header = "X-Client-Key", CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage();
        ConfigureRequest(request, mock.App.Urls.First(), query, key, header);
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        return await client.SendAsync(request, cancellationToken).WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
    }

    internal static void ConfigureRequest(HttpRequestMessage request, string baseAddress, string query, string? key, string header)
    {
        request.Method = HttpMethod.Get;
        request.RequestUri = MockRequestAddress.Build(baseAddress, query);
        if (key is not null && !request.Headers.TryAddWithoutValidation(header, key))
        {
            throw new ArgumentException("Could not add the request header.", nameof(header));
        }
    }

    public static async Task<System.Net.HttpStatusCode> MockStatusAsync(Servers mock, string query, string? key = Servers.MockKey, string header = "X-Client-Key")
    {
        using var response = await MockGetAsync(mock, query, key, header);
        return response.StatusCode;
    }
}
