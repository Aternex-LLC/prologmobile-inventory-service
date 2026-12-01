using System.Net;

namespace Inventory.Tests;

internal sealed class CutOffContent : HttpContent
{
    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => Task.FromException(new IOException("The connection was reset"));

    protected override bool TryComputeLength(out long length)
    {
        length = 0;
        return false;
    }
}
