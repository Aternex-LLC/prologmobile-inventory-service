namespace Inventory.Tests;

internal sealed class TrackedContent(string body) : StringContent(body)
{
    public bool Disposed { get; private set; }

    protected override void Dispose(bool disposing)
    {
        Disposed = true;
        base.Dispose(disposing);
    }
}
