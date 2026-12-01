using Examples.Delegates;

namespace Examples.Events;

public sealed class PriceBoard
{
    private readonly Dictionary<string, decimal> _prices = [];

    public event PriceChangedHandler? PriceChanged;

    public event EventHandler? Cleared;

    public void SetPrice(string sku, decimal price)
    {
        var old = _prices.GetValueOrDefault(sku);
        _prices[sku] = price;
        PriceChanged?.Invoke(sku, old, price);
    }

    public void Clear()
    {
        _prices.Clear();
        Cleared?.Invoke(this, EventArgs.Empty);
    }
}
