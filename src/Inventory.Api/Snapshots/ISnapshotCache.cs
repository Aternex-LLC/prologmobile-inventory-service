using System.Diagnostics.CodeAnalysis;

namespace Inventory.Api;

internal interface ISnapshotCache
{
    bool TryGet([NotNullWhen(true)] out InventoryResponse? snapshot);

    void Store(InventoryResponse snapshot);
}
