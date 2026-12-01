using Inventory.Api;
using Microsoft.Extensions.Logging;

namespace Inventory.Tests;

internal static class Endpoints
{
    public static InventoryEndpoint Create(IInventoryCollector collector, RefreshGate gate, TimeProvider? time = null, int cacheSeconds = 0, ILogger<InventoryEndpoint>? logger = null) => new InventoryEndpoint(logger ?? new ListLogger<InventoryEndpoint>(), SnapshotChecks.Source(Reader(collector), time ?? TimeProvider.System, cacheSeconds, gate));

    public static InventoryReader Reader(IInventoryCollector collector) => new InventoryReader(collector, new InventoryAggregator(), Endpoints.Mapper());

    public static ResponseMapper Mapper() => new ResponseMapper(new UsdFormatter());
}
