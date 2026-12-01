using Inventory.Api;

namespace Inventory.Tests;

public sealed class RecordPageTests
{
    [Fact]
    public void New_RecordPage_1_1_1_0_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new RecordPage(1, 1, 1, 0, null!));
    }

    [Fact]
    public void New_RecordPage_1_1_1_1_new_SourceRecord_null_throws_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new RecordPage(1, 1, 1, 1, new SourceRecord[] { null! }));
    }

    [Fact]
    public void Records_are_immutable_and_detached_from_the_input()
    {
        var input = new[] { Sample.Valid(1) };
        var page = new RecordPage(1, 1, 1, 1, input);
        input[0] = Sample.Valid(2);
        Assert.Throws<NotSupportedException>(() => ((IList<SourceRecord>)page.Records).Clear());
        Assert.Equal(1, page.Records.Single().Id);
    }
}
