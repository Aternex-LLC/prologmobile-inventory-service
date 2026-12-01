namespace Examples.Enums;

[Flags]
public enum DeliveryOptions : byte
{
    None = 0,
    Express = 1 << 0,
    Signature = 1 << 1,
    Insured = 1 << 2,
    Weekend = 1 << 3
}
