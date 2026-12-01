namespace Examples.Structs;

public readonly struct Temperature
{
    public const decimal AbsoluteZero = -273.15m;

    public Temperature(decimal celsius)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(celsius, AbsoluteZero);
        Celsius = celsius;
    }

    public decimal Celsius { get; }

    public decimal Fahrenheit => (Celsius * 9m / 5m) + 32m;

    public static Temperature operator +(Temperature left, decimal degrees) => new(left.Celsius + degrees);

    public static bool operator >(Temperature left, Temperature right) => left.Celsius > right.Celsius;

    public static bool operator <(Temperature left, Temperature right) => left.Celsius < right.Celsius;

    public static explicit operator decimal(Temperature temperature) => temperature.Celsius;

    public static implicit operator Temperature(decimal celsius) => new(celsius);
}
