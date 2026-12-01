using Inventory.Api;

namespace Inventory.Tests;

internal static class ApiServers
{
    public static async Task<Servers> StartApiAsync(Servers mock, params string[] settings)
    {
        var app = await StartApiAppAsync(new Uri(mock.App.Urls.First() + "/"), settings);
        return new Servers(app);
    }

    public static Task<Servers> StartApiAsync(WebApplication upstream, params string[] settings) => StartApiAsync(new Uri(upstream.Urls.First() + "/"), settings);

    public static async Task<Servers> StartApiAsync(Uri upstream, params string[] settings)
    {
        var app = await StartApiAppAsync(upstream, settings);
        return new Servers(app);
    }

    private static async Task<WebApplication> StartApiAppAsync(Uri upstream, params string[] settings)
    {
        var app = CreateApi(upstream, settings);
        try
        {
            await app.StartAsync().WaitAsync(TimeSpan.FromSeconds(10));
            return app;
        }
        catch
        {
            await app.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            throw;
        }
    }

    public static WebApplication CreateApi(Uri upstream, params string[] settings) => Inventory.Api.Program.CreateApp(["--urls=http://127.0.0.1:0", $"--Upstream:BaseUrl={upstream}", $"--Upstream:ApiKey={Servers.MockKey}", "--Upstream:ApiKeyHeader=X-Client-Key", "--Upstream:AttemptTimeoutMs=2000", "--Upstream:TotalTimeoutMs=20000", "--Upstream:RetryDelayMs=1", "--Upstream:MaxRetryAttempts=2", "--Upstream:CircuitMinimumThroughput=50", "--Upstream:ConcurrencyLimit=400", "--Upstream:MaxResponseBytes=524288", "--Collector:PageSize=17", "--Collector:MaxPages=900", "--Snapshot:CacheSeconds=45", "--Snapshot:SnapshotTimeoutMs=90000", "--Host:RequestsPerMinute=7", .. settings]);
}
