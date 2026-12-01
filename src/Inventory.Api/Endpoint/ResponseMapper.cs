using System.Collections.Immutable;
using Inventory.Api.Common;

namespace Inventory.Api;

internal sealed class ResponseMapper : IResponseMapper
{
    private readonly IMoneyFormatter _formatter;

    public ResponseMapper(IMoneyFormatter formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        _formatter = formatter;
    }

    public InventoryResponse Map(AggregateResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var places = result.MoneyPlaces;
        return new InventoryResponse(result.Categories.Select(summary => Category(summary, places)).ToImmutableList(), result.ExcludedItems.Select(entry => Excluded(entry, places)).ToImmutableList());
    }

    private ExcludedItemResponse Excluded(ExcludedItem entry, int places)
    {
        var item = entry.Item;
        var (price, display) = Money(item.Price, places);
        return new ExcludedItemResponse(item.Id, item.Name, item.Category, price, display, item.Quantity, item.LastUpdated.UtcDateTime, entry.Reason);
    }

    private CategoryResponse Category(CategorySummary summary, int places)
    {
        var newest = summary.MostRecentlyUpdated;
        var (total, display) = Money(summary.TotalInventoryValue, places);
        return new CategoryResponse(summary.Category, total, display, summary.AvailableRecordCount, new RecordReference(newest.Id, newest.Name, newest.LastUpdated.UtcDateTime), summary.Items.Select(item => Item(item, places)).ToImmutableList());
    }

    private ItemResponse Item(InventoryItem item, int places)
    {
        var (price, display) = Money(item.Price, places);
        return new ItemResponse(item.Id, item.Name, price, display, item.Quantity, item.LastUpdated.UtcDateTime);
    }

    private (decimal Value, string Display) Money(decimal amount, int places)
    {
        var value = amount.AsCurrency(places);
        return (value, _formatter.Display(value));
    }
}
