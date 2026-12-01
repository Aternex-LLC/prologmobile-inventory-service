using Examples.Interfaces;

namespace Examples.Structs;

public readonly record struct FlatRate(decimal Amount) : IShippingRate<FlatRate>
{
    public static FlatRate Zero { get; } = new(0m);

    public static FlatRate operator +(FlatRate left, FlatRate right) => new(left.Amount + right.Amount);
}
