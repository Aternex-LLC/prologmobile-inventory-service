using System.Text;

namespace Examples.Disposal;

public sealed class ReportWriter : IAsyncDisposable
{
    private readonly Stream _stream;

    public ReportWriter(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        _stream = stream;
    }

    public static async Task WriteToFileAsync(string path, string text, CancellationToken cancellationToken)
    {
        await using var file = File.Create(path);
        await using var writer = new ReportWriter(file);
        await writer.WriteAsync(text, cancellationToken);
    }

    public async Task WriteAsync(string text, CancellationToken cancellationToken)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        await _stream.WriteAsync(bytes, cancellationToken);
    }

    public ValueTask DisposeAsync() => _stream.DisposeAsync();
}
