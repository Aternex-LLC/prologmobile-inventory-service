using System.Globalization;
using Inventory.Api;

namespace Inventory.Tests;

internal static class Sample
{
    public static readonly DateTimeOffset Moment = new(2026, 10, 15, 12, 30, 0, TimeSpan.Zero);

    public static SourceRecord Valid(int id) => new SourceRecord(id, $"Item {id}", "Tools", 2.5m, 4, Moment.AddHours(id).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));

    public static InventoryItem Item(int id) => new InventoryItem(id, $"ITEM {id}", "TOOLS", 2.5m, 4, Moment.AddHours(id));

    public static InventoryItem Item(int id, string category, decimal price, int quantity) => new InventoryItem(id, $"ITEM {id}", category, price, quantity, Moment.AddHours(id));

    public static IReadOnlyList<SourceRecord> ValidRecords(int count) => Enumerable.Range(1, count).Select(Valid).ToList();

    public static RecordPage Page(int page, int pageSize, int totalPages, int totalRecords, params SourceRecord[] records) => new RecordPage(page, pageSize, totalPages, totalRecords, records);

    public static FakePageSource Upstream(IReadOnlyList<SourceRecord> records)
    {
        return new FakePageSource((page, size) =>
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
            ArgumentOutOfRangeException.ThrowIfLessThan(size, PageRules.MinPageSize);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(size, PageRules.MaxPageSize);
            var offset = Offset(page, size);
            return new PageLoaded(new RecordPage(page, size, PageRules.ExpectedPages(records.Count, size), records.Count, records.Skip(offset).Take(size).ToList()));
        });
    }

    internal static int Offset(int page, int size) => (int)Math.Min((long)(page - 1) * size, int.MaxValue);
}
