using Inventory.Api;

namespace Inventory.Tests;

internal sealed class OverflowingMapper : IResponseMapper
{
    public InventoryResponse Map(AggregateResult result)
    {
        throw new OverflowException();
    }
}
