namespace Examples.Disposal;

public sealed class TempFolder : IDisposable
{
    private bool _disposed;

    public TempFolder(string root)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        FullPath = Path.Combine(root, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(FullPath);
    }

    public string FullPath { get; }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Directory.Delete(FullPath, recursive: true);
        _disposed = true;
    }

    public string Combine(string name)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return Path.Combine(FullPath, name);
    }
}
