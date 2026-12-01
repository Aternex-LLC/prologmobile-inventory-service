using Examples.Enums;

namespace Examples.Guards;

public sealed class Booking
{
    private bool _disposed;

    public static int Seats(int requested, int available, DeliveryOptions options, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(requested);
        ArgumentOutOfRangeException.ThrowIfZero(available);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(requested, available);
        if (!Enum.IsDefined(options))
        {
            throw new ArgumentOutOfRangeException(nameof(options));
        }

        cancellationToken.ThrowIfCancellationRequested();
        return requested;
    }

    public void Close()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _disposed = true;
    }
}
