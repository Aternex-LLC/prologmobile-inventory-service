using System.Net;

namespace Inventory.Tests;

internal sealed class StalledContent : HttpContent
{
    private readonly TaskCompletionSource? _bodyStarted;

    public StalledContent(TaskCompletionSource? bodyStarted = null)
    {
        _bodyStarted = bodyStarted;
    }

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => SerializeToStreamAsync(stream, context, CancellationToken.None);

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
    {
        _bodyStarted?.TrySetResult();
        return Task.Delay(Timeout.Infinite, cancellationToken);
    }

    protected override bool TryComputeLength(out long length)
    {
        length = 0;
        return false;
    }
}
