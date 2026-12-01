namespace Examples.Generics;

public static class Ranges
{
    public static T Clamp<T>(T value, T min, T max)
        where T : IComparable<T>
    {
        if (value.CompareTo(min) < 0)
        {
            return min;
        }

        return value.CompareTo(max) > 0 ? max : value;
    }

    public static TOut[] MapAll<TIn, TOut>(IReadOnlyList<TIn> items, Func<TIn, TOut> map)
        where TIn : notnull
        where TOut : notnull => [.. items.Select(map)];
}
