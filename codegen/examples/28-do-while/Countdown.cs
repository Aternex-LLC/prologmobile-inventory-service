namespace Examples.Loops;

public static class Countdown
{
    public static IReadOnlyList<int> From(int start)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        var values = new List<int>();
        do
        {
            values.Add(start);
            start--;
        }
        while (start >= 0);

        return values;
    }
}
