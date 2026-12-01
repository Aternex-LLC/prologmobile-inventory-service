using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventory.Api;
using Microsoft.Extensions.Logging;

namespace Inventory.Tests;

public sealed class PageBodyReaderTests
{
    [Fact]
    public async Task Await_PageBodyReader_AnswerAsync_null_3_new_ListLogger_object_CancellationToken_None_throws_ArgumentNullExceptionAsync()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => PageBodyReader.AnswerAsync(null!, 3, new ListLogger<object>(), CancellationToken.None));
    }

    [Fact]
    public async Task Null_logger_is_rejectedAsync()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.OK);
        await Assert.ThrowsAsync<ArgumentNullException>(() => PageBodyReader.AnswerAsync(response, 3, null!, CancellationToken.None));
    }

    [Fact]
    public async Task Unsupported_charset_valid_body_returns_bad_bodyAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":0,"totalRecords":0,"records":[]}""";
        using var response = await BrokenAnswers.Charset(body, "utf-7")(CancellationToken.None);
        var logger = new ListLogger<object>();
        var result = await PageBodyReader.AnswerAsync(response, 3, logger, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 3, 0, 200), result);
        Assert.Equal(LogLevel.Warning, logger.Levels.Single());
        Assert.True(logger.Messages.Single().Contains("Invalid upstream encoding", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Zero_values_and_fractional_offset_timestamp_are_read_as_sentAsync()
    {
        var body = """{"page":0,"pageSize":0,"totalPages":0,"totalRecords":0,"records":[{"id":0,"name":"Bolt","category":"Tools","price":0,"quantity":0,"lastUpdated":"2026-10-15T14:30:00.1234567+00:00"}]}""";
        using var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };
        var result = await PageBodyReader.AnswerAsync(response, 3, new ListLogger<object>(), CancellationToken.None);
        var page = ((PageLoaded)result).Page;
        Assert.Equal(0, page.Page);
        Assert.Equal(0, page.PageSize);
        Assert.Equal(0, page.TotalPages);
        Assert.Equal(0, page.TotalRecords);
        Assert.Equal(new SourceRecord(0, "Bolt", "Tools", 0m, 0, "2026-10-15T14:30:00.1234567+00:00"), page.Records!.Single());
    }

    [Fact]
    public async Task Maximum_numeric_values_and_plain_utc_timestamp_are_read_as_sentAsync()
    {
        var body = """{"page":2147483647,"pageSize":2147483647,"totalPages":2147483647,"totalRecords":2147483647,"records":[{"id":2147483647,"name":"Bolt","category":"Tools","price":79228162514264337593543950335,"quantity":2147483647,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };
        var result = await PageBodyReader.AnswerAsync(response, 3, new ListLogger<object>(), CancellationToken.None);
        var page = ((PageLoaded)result).Page;
        Assert.Equal(int.MaxValue, page.Page);
        Assert.Equal(int.MaxValue, page.PageSize);
        Assert.Equal(int.MaxValue, page.TotalPages);
        Assert.Equal(int.MaxValue, page.TotalRecords);
        Assert.Equal(new SourceRecord(int.MaxValue, "Bolt", "Tools", decimal.MaxValue, int.MaxValue, "2026-10-15T14:30:00Z"), page.Records!.Single());
    }

    [Fact]
    public async Task Unknown_member_logs_json_diagnostics_and_preserves_bad_bodyAsync()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"page\":1,\"unexpected\":true}") };
        var logger = new ListLogger<object>();
        var result = await PageBodyReader.AnswerAsync(response, 3, logger, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(new CollectFailed(Problem.BadBody, 3, 0, 200), result);
        Assert.Equal(LogLevel.Warning, logger.Levels.Single());
        Assert.True(logger.Messages.Single().Contains("unexpected", StringComparison.Ordinal));
        var fields = logger.States.Single().ToDictionary(pair => pair.Key, pair => pair.Value);
        Assert.Equal((object)3, fields["Page"]);
        Assert.True(fields["Path"] is string);
        Assert.True(fields["LineNumber"] is long);
        Assert.True(fields["BytePositionInLine"] is long);
    }
}
