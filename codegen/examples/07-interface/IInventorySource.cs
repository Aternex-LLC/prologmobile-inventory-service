using Examples.Records;

namespace Examples.Interfaces;

public interface IInventorySource
{
    string Name { get; }

    Task<IReadOnlyList<InventoryLine>> GetLinesAsync(int page, CancellationToken cancellationToken);
}
