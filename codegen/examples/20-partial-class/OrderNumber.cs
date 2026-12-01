namespace Examples.Partials;

public sealed partial class OrderNumber
{
    public const string Prefix = "ORD-";

    private readonly int _value;

    public OrderNumber(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
        _value = value;
    }

    public override string ToString() => $"{Prefix}{_value:D6}";
}
