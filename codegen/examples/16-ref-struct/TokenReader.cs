namespace Examples.Structs;

public ref struct TokenReader
{
    private ReadOnlySpan<char> _remaining;

    public TokenReader(ReadOnlySpan<char> text)
    {
        _remaining = text;
    }

    public bool TryRead(out ReadOnlySpan<char> token)
    {
        var separator = _remaining.IndexOf(',');
        if (separator < 0)
        {
            token = _remaining;
            _remaining = [];
            return !token.IsEmpty;
        }

        token = _remaining[..separator];
        _remaining = _remaining[(separator + 1)..];
        return true;
    }
}
