namespace Examples.LocalFunctions;

public static class Fibonacci
{
    public static long Nth(int n)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(n);
        return Next(0, 1, n);

        static long Next(long previous, long current, int remaining) => remaining == 0 ? previous : Next(current, previous + current, remaining - 1);
    }
}
