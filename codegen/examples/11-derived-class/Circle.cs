namespace Examples.Shapes;

public sealed class Circle : Shape
{
    private readonly decimal _radius;

    public Circle(decimal radius)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(radius);
        _radius = radius;
    }

    public override decimal Area() => 3.14159m * _radius * _radius;
}
