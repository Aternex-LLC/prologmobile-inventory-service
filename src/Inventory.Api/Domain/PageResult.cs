namespace Inventory.Api;

internal abstract record PageResult : CollectResult
{
    private protected PageResult()
        : base()
    {
    }
}
