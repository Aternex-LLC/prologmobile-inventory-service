namespace Examples.Interfaces;

public interface IShippingRate<TSelf>
    where TSelf : IShippingRate<TSelf>
{
    static abstract TSelf Zero { get; }

    decimal Amount { get; }

    static abstract TSelf operator +(TSelf left, TSelf right);

    bool IsFree() => Amount == 0m;
}
