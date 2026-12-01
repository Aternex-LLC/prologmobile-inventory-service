using System.Net;
using System.Text;

namespace Inventory.Tests;

internal sealed class UnsizedContent : HttpContent
{
    private readonly byte[] _body;

    public UnsizedContent(string body)
    {
        _body = Encoding.UTF8.GetBytes(body);
    }

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => stream.WriteAsync(_body.AsMemory()).AsTask();

    protected override bool TryComputeLength(out long length)
    {
        length = 0;
        return false;
    }
}
