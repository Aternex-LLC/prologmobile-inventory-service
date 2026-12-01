using Inventory.Api;

namespace Inventory.Tests;

public sealed class RecordPageWireTests
{
    [Fact]
    public void A_null_record_list_is_a_bad_body()
    {
        var result = new RecordPageWire(1, 2, 1, 0, null).ToResult();
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 0), result);
    }

    [Fact]
    public void A_null_record_after_a_valid_record_is_invalid()
    {
        var result = new RecordPageWire(2, 2, 2, 2, new SourceRecord?[] { Sample.Valid(1), null }).ToResult();
        Assert.Equal(new CollectFailed(Problem.InvalidRecord, 2, 0, 0), result);
    }

    [Fact]
    public void A_null_record_is_invalid()
    {
        var result = new RecordPageWire(2, 2, 2, 1, new SourceRecord?[] { null }).ToResult();
        Assert.Equal(new CollectFailed(Problem.InvalidRecord, 2, 0, 0), result);
    }

    [Fact]
    public void Valid_records_become_an_immutable_domain_page()
    {
        var records = new SourceRecord?[] { Sample.Valid(1) };
        var page = ((PageLoaded)new RecordPageWire(1, 2, 1, 1, records).ToResult()).Page;
        records[0] = Sample.Valid(2);
        Assert.Equal(1, page.Records.Single().Id);
        Assert.Throws<NotSupportedException>(() => ((IList<SourceRecord>)page.Records).Clear());
    }
}
