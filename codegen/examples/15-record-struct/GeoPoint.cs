namespace Examples.Structs;

public readonly record struct GeoPoint(double Latitude, double Longitude)
{
    public static GeoPoint Origin { get; } = new(0, 0);

    public GeoPoint WithLatitude(double latitude) => this with { Latitude = latitude };
}
