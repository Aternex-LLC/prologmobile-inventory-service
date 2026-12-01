namespace Examples.Generics;

public sealed class LookupTable<TKey, TValue>
    where TKey : notnull
{
    private readonly Dictionary<TKey, TValue> _values = [];

    public int Count => _values.Count;

    public void AddRange(IEnumerable<KeyValuePair<TKey, TValue>> pairs)
    {
        ArgumentNullException.ThrowIfNull(pairs);
        foreach (var pair in pairs)
        {
            if (_values.ContainsKey(pair.Key))
            {
                continue;
            }

            _values[pair.Key] = pair.Value;
        }
    }

    public int CountUntil(IReadOnlyList<TKey> keys, TKey stop)
    {
        ArgumentNullException.ThrowIfNull(keys);
        var index = 0;
        while (index < keys.Count)
        {
            if (EqualityComparer<TKey>.Default.Equals(keys[index], stop))
            {
                break;
            }

            index++;
        }

        return index;
    }

    public TValue? Find(TKey key) => _values.TryGetValue(key, out var value) ? value : default;
}
