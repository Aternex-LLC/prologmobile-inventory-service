namespace Examples.Properties;

public sealed class Thermostat
{
    private readonly decimal[] _history = new decimal[24];

    public decimal Target
    {
        get => field;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 5m);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 30m);
            field = value;
        }
    }

    public string? Room
    {
        get;
        init
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            field = value.Trim();
        }
    }

    public string Label { get; private set; } = "Main";

    public decimal this[int hour]
    {
        get => _history[hour];
        set => _history[hour] = value;
    }

    public void Rename(string label)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        Label = label.Trim();
    }
}
