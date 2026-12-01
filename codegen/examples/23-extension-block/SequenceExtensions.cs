namespace Examples.Extensions;

public static class SequenceExtensions
{
    extension<T>(IReadOnlyList<T> items)
    {
        public bool IsEmpty => items.Count == 0;

        public T? SecondOrDefault() => items.Count > 1 ? items[1] : default;
    }
}
