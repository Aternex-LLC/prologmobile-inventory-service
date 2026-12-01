using System.Globalization;
using Inventory.Api;

namespace Inventory.Mock;

internal static class MockCatalog
{
    private static readonly string[] Categories = ["Electronics", "Furniture", "Grocery", "Office", "Tools", "Toys"];
    private static readonly DateTimeOffset Start = new(2026, 9, 1, 0, 0, 0, TimeSpan.Zero);

    public static IReadOnlyList<SourceRecord> Records(int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 0);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, 1000000);
        return Enumerable.Range(1, count).Select(Record).ToList().AsReadOnly();
    }

    public static SourceRecord Record(int index)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(index, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, 1000000);
        return new SourceRecord(1000 + index, $"Item {index:D3}", Categories[index % Categories.Length], Price(index), Quantity(index), LastUpdated(index));
    }

    private static decimal Price(int index) => 1m + ((index * 37) % 5000 / 100m) + (index % 7 == 0 ? 0.005m : 0m);

    private static int Quantity(int index) => index % 5 == 0 ? 0 : index % 23;

    private static string LastUpdated(int index) => Start.AddMinutes((index * 97) % 2000).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

    public static RecordPage Page(IReadOnlyList<SourceRecord> records, int page, int pageSize) => PageCore(records, () => records.Count, index => records[index], page, pageSize);

    public static RecordPage Page(LazyMockRecords records, int page, int pageSize) => PageCore(records, () => records.Count, index => records[index], page, pageSize);

    private static RecordPage PageCore(object records, Func<int> getCount, Func<int, SourceRecord> record, int page, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, PageRules.MinPageSize);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageSize, PageRules.MaxPageSize);
        var count = getCount();
        var offset = PageOffset(count, page, pageSize);
        var totalPages = (int)(((long)count + pageSize - 1) / pageSize);
        return new RecordPage(page, pageSize, totalPages, count, Enumerable.Range(offset, Math.Min(pageSize, count - offset)).Select(record).ToList().AsReadOnly());
    }

    private static int PageOffset(int count, int page, int pageSize) => (int)Math.Min((long)(page - 1) * pageSize, count);
}
