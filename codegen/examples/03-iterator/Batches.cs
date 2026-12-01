namespace Examples.Iterators;

public static class Batches
{
    public static IEnumerable<IReadOnlyList<T>> Split<T>(IReadOnlyList<T> items, int size)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);
        for (var start = 0; start < items.Count; start += size)
        {
            yield return items.Skip(start).Take(size).ToArray();
        }
    }
}
