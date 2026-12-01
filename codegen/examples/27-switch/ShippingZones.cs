namespace Examples.Switches;

public static class ShippingZones
{
    public static string ZoneFor(string countryCode) => countryCode switch
    {
        "US" or "CA" => "North America",
        "GB" or "FR" or "DE" => "Europe",
        _ => "International",
    };

    public static decimal Surcharge(int weightGrams)
    {
        switch (weightGrams)
        {
            case <= 0:
                throw new ArgumentOutOfRangeException(nameof(weightGrams));
            case < 1000:
                return 0m;
            default:
                return 7.5m;
        }
    }

    public static string Describe(object? value)
    {
        var description = value switch
        {
            null => "nothing",
            int number when number < 0 => "negative number",
            int => "number",
            string { Length: 0 } => "empty text",
            string text => $"text of {text.Length}",
            _ => "something else",
        };
        return description;
    }

    public static int Priority(string level)
    {
        var priority = 0;
        switch (level)
        {
            case "high":
            case "urgent":
                priority = 2;
                break;
            case "normal":
                priority = 1;
                break;
        }

        return priority;
    }
}
