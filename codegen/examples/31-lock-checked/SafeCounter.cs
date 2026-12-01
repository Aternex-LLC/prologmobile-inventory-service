namespace Examples.Concurrency;

public sealed class SafeCounter
{
    private readonly Lock _gate = new();
    private long _value;

    public long Value
    {
        get
        {
            lock (_gate)
            {
                return _value;
            }
        }
    }

    public static int AddWrapping(int left, int right)
    {
        unchecked
        {
            return left + right;
        }
    }

    public void Add(long amount)
    {
        lock (_gate)
        {
            checked
            {
                _value += amount;
            }
        }
    }
}
