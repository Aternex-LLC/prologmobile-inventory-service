namespace Examples.Shapes;

public abstract class Shape
{
    public abstract decimal Area();

    public string Describe() => $"{GetType().Name} with area {Area():0.00}";
}
