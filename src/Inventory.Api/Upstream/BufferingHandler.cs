using System.Net;
using Microsoft.Extensions.Options;

namespace Inventory.Api;

internal sealed class BufferingHandler : DelegatingHandler
{
    private readonly UpstreamOptions _options;

    public BufferingHandler(IOptions<UpstreamOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);
        response.RequestMessage = request;
        try
        {
            await response.Content.LoadIntoBufferAsync(_options.MaxResponseBytes, cancellationToken);
            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }
}
