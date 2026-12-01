using Inventory.Mock;
using Microsoft.AspNetCore.Builder;

namespace Inventory.Tests;

internal sealed class Servers : IAsyncDisposable
{
    public const string MockKey = "fixture-key-7";

    private readonly WebApplication _app;

    internal Servers(WebApplication app)
    {
        _app = app;
    }

    public WebApplication App => _app;

    public static async Task<Servers> StartMockAsync(params string[] settings)
    {
        var app = Inventory.Mock.MockProgram.CreateMockApp(["--urls=http://127.0.0.1:0", $"--Mock:ApiKey={MockKey}", "--Mock:ApiKeyHeader=X-Client-Key", "--Mock:RecordCount=157", "--Mock:FailPages=", "--Mock:FailOncePages=", .. settings]);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            await app.StartAsync(timeout.Token).WaitAsync(TimeSpan.FromSeconds(10));
            return new Servers(app);
        }
        catch
        {
            await app.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            throw;
        }
    }

    public ValueTask DisposeAsync() => new ValueTask(_app.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10)));
}
