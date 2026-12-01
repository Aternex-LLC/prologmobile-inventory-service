using Inventory.Api;

namespace Inventory.Tests;

internal static class ApiCalls
{
    public static Task<HttpResponseMessage> InventoryAsync(Servers api) => GetPathAsync(api, InventoryEndpoint.Route);

    public static async Task<HttpResponseMessage> GetPathAsync(Servers app, string path)
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var client = new HttpClient();
        return await client.GetAsync(new Uri(app.App.Urls.First() + path), cancellation.Token).WaitAsync(TimeSpan.FromSeconds(35));
    }
}
