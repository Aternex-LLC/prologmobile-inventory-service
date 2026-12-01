using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventory.Api;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Polly.CircuitBreaker;
using Polly.RateLimiting;
using Polly.Timeout;

namespace Inventory.Tests;

public sealed class RecordsClientTests
{
    [Fact]
    public void New_RecordsClient_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new RecordsClient(null!));
    }

    [Fact]
    public async Task Supplied_logger_receives_invalid_json_diagnosticsAsync()
    {
        using var handler = new ScriptedHandler(Answers.JsonText("{"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var logger = new ListLogger<RecordsClient>();
        var result = await new RecordsClient(client, logger).GetPageAsync(1, 1, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
        Assert.Equal(LogLevel.Warning, logger.Levels.Single());
        Assert.True(logger.Messages.Single().Contains("Invalid upstream JSON", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Invalid_pagination_is_rejected_before_sendingAsync()
    {
        using var handler = new ScriptedHandler(Answers.Status(HttpStatusCode.BadRequest));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var subject = new RecordsClient(client);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => subject.GetPageAsync(-1, 1, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => subject.GetPageAsync(0, 1, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => subject.GetPageAsync(1, PageRules.MinPageSize - 1, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => subject.GetPageAsync(1, PageRules.MaxPageSize + 1, CancellationToken.None));
        Assert.Equal(0, handler.Used);
    }

    [Fact]
    public async Task Pagination_boundary_values_are_sentAsync()
    {
        using var handler = new ScriptedHandler(Answers.Json(Sample.Page(1, PageRules.MinPageSize, 0, 0)), Answers.Json(Sample.Page(2, PageRules.MaxPageSize, 0, 0)));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var subject = new RecordsClient(client);
        Assert.True(await subject.GetPageAsync(1, PageRules.MinPageSize, CancellationToken.None) is PageLoaded);
        Assert.True(await subject.GetPageAsync(2, PageRules.MaxPageSize, CancellationToken.None) is PageLoaded);
        Assert.Equal($"/api/records?page=1&pageSize={PageRules.MinPageSize}", handler.Requests.First().RequestUri!.PathAndQuery);
        Assert.Equal($"/api/records?page=2&pageSize={PageRules.MaxPageSize}", handler.Requests.Last().RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task The_page_number_has_no_upper_limit_below_int_max_valueAsync()
    {
        using var handler = new ScriptedHandler(Answers.Json(Sample.Page(int.MaxValue, 1, 0, 0)));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var subject = new RecordsClient(client);
        Assert.True(await subject.GetPageAsync(int.MaxValue, 1, CancellationToken.None) is PageLoaded);
        Assert.Equal($"/api/records?page={int.MaxValue}&pageSize=1", handler.Requests.Single().RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task A_page_is_requested_with_the_key_and_readAsync()
    {
        using var handler = new ScriptedHandler(Answers.Json(Sample.Page(2, 2, 2, 3, Sample.Valid(3))));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(2, 2, CancellationToken.None);
        Assert.Equal(Sample.Valid(3), ((PageLoaded)result).Page.Records!.Single());
        Assert.Equal("/api/records?page=2&pageSize=2", handler.Requests.Single().RequestUri!.PathAndQuery);
        Assert.Equal(UpstreamClientChecks.Key, handler.Requests.Single().Headers.GetValues(Clients.Header).Single());
    }

    [Fact]
    public async Task A_camelCase_page_with_numbers_unquoted_is_read_as_sentAsync()
    {
        var body = """{"page":1,"pageSize":1,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":"Tools","price":3.595,"quantity":2,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 1, CancellationToken.None);
        Assert.Equal(new SourceRecord(7, "Bolt", "Tools", 3.595m, 2, "2026-10-15T14:30:00Z"), ((PageLoaded)result).Page.Records!.Single());
        Assert.Equal(3, ((PageLoaded)result).Page.Records!.Single()!.Price!.Value.Scale);
    }

    [Fact]
    public async Task A_fractional_second_utc_timestamp_and_zero_price_are_read_as_sentAsync()
    {
        var body = """{"page":1,"pageSize":1,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":"Tools","price":0,"quantity":2,"lastUpdated":"2026-10-15T14:30:00.1234567Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 1, CancellationToken.None);
        Assert.Equal(new SourceRecord(7, "Bolt", "Tools", 0m, 2, "2026-10-15T14:30:00.1234567Z"), ((PageLoaded)result).Page.Records!.Single());
    }

    [Fact]
    public async Task An_explicit_utc_offset_and_six_decimal_price_are_read_as_sentAsync()
    {
        var body = """{"page":1,"pageSize":1,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":"Tools","price":2.123456,"quantity":2,"lastUpdated":"2026-10-15T14:30:00+00:00"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 1, CancellationToken.None);
        var record = ((PageLoaded)result).Page.Records!.Single()!;
        Assert.Equal(new SourceRecord(7, "Bolt", "Tools", 2.123456m, 2, "2026-10-15T14:30:00+00:00"), record);
        Assert.Equal(6, record.Price!.Value.Scale);
    }

    [Fact]
    public async Task Numeric_read_boundaries_preserve_int_and_decimal_valuesAsync()
    {
        foreach (var value in new[] { (int.MinValue, decimal.MinValue), (int.MaxValue, decimal.MaxValue) })
        {
            var body = $"{{\"page\":{value.Item1},\"pageSize\":{value.Item1},\"totalPages\":{value.Item1},\"totalRecords\":{value.Item1},\"records\":[{{\"id\":{value.Item1},\"name\":\"Bolt\",\"category\":\"Tools\",\"price\":{value.Item2.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"quantity\":{value.Item1},\"lastUpdated\":\"2026-10-15T14:30:00Z\"}}]}}";
            using var handler = new ScriptedHandler(Answers.JsonText(body));
            using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
            var result = await new RecordsClient(client).GetPageAsync(1, 1, CancellationToken.None);
            var page = ((PageLoaded)result).Page;
            Assert.Equal(value.Item1, page.Page);
            Assert.Equal(value.Item1, page.PageSize);
            Assert.Equal(value.Item1, page.TotalPages);
            Assert.Equal(value.Item1, page.TotalRecords);
            Assert.Equal(value.Item1, page.Records!.Single()!.Id);
            Assert.Equal(value.Item1, page.Records!.Single()!.Quantity);
            Assert.Equal(value.Item2, page.Records!.Single()!.Price);
        }
    }

    [Fact]
    public async Task Numeric_read_values_outside_int_and_decimal_ranges_are_bad_bodiesAsync()
    {
        foreach (var field in new[] { "page", "pageSize", "totalPages", "totalRecords", "id", "quantity", "price" })
        {
            foreach (var value in field == "price" ? new[] { "-79228162514264337593543950336", "79228162514264337593543950336" } : new[] { "-2147483649", "2147483648" })
            {
                var body = "{\"page\":1,\"pageSize\":1,\"totalPages\":1,\"totalRecords\":1,\"records\":[{\"id\":1,\"name\":\"Bolt\",\"category\":\"Tools\",\"price\":1,\"quantity\":1,\"lastUpdated\":\"2026-10-15T14:30:00Z\"}]}".Replace($"\"{field}\":1", $"\"{field}\":{value}", StringComparison.Ordinal);
                using var handler = new ScriptedHandler(Answers.JsonText(body));
                using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
                Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), await new RecordsClient(client).GetPageAsync(1, 1, CancellationToken.None));
            }
        }
    }

    [Fact]
    public async Task A_success_other_than_200_is_an_upstream_statusAsync()
    {
        using var handler = new ScriptedHandler(Answers.Status(HttpStatusCode.NoContent));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.UpstreamStatus, 1, 0, 204), result);
    }

    [Fact]
    public void The_real_primary_handler_does_not_follow_redirects()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(UpstreamClientChecks.Options(100, 3000, 1000)));
        UpstreamClientServices.AddUpstreamClient<IRecordPageSource, RecordsClient>(services);
        using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IHttpMessageHandlerFactory>();
        using var pipeline = factory.CreateHandler(nameof(IRecordPageSource));
        Assert.False(Wire.PrimaryOf(pipeline).AllowAutoRedirect);
    }

    [Fact]
    public async Task A_redirect_is_not_followedAsync()
    {
        using var handler = new ScriptedHandler(Answers.Status(HttpStatusCode.Found));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.UpstreamStatus, 1, 0, 302), result);
    }

    [Fact]
    public async Task Missing_totals_are_a_bad_bodyAsync()
    {
        using var handler = new ScriptedHandler(Answers.JsonText("{\"page\":1,\"pageSize\":2,\"records\":[]}"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_missing_total_records_is_a_bad_bodyAsync()
    {
        using var handler = new ScriptedHandler(Answers.JsonText("{\"page\":1,\"pageSize\":2,\"totalPages\":0,\"records\":[]}"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_missing_total_pages_is_a_bad_bodyAsync()
    {
        using var handler = new ScriptedHandler(Answers.JsonText("{\"page\":1,\"pageSize\":2,\"totalRecords\":0,\"records\":[]}"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_null_total_records_is_a_bad_bodyAsync()
    {
        using var handler = new ScriptedHandler(Answers.JsonText("{\"page\":1,\"pageSize\":2,\"totalPages\":0,\"totalRecords\":null,\"records\":[]}"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_null_total_pages_is_a_bad_bodyAsync()
    {
        using var handler = new ScriptedHandler(Answers.JsonText("{\"page\":1,\"pageSize\":2,\"totalPages\":null,\"totalRecords\":0,\"records\":[]}"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_missing_page_member_is_a_bad_bodyAsync()
    {
        var body = """{"pageSize":2,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":"Tools","price":3.5,"quantity":2,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_null_page_member_is_a_bad_bodyAsync()
    {
        var body = """{"page":null,"pageSize":2,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":"Tools","price":3.5,"quantity":2,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_missing_pageSize_member_is_a_bad_bodyAsync()
    {
        var body = """{"page":1,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":"Tools","price":3.5,"quantity":2,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_null_pageSize_member_is_a_bad_bodyAsync()
    {
        var body = """{"page":1,"pageSize":null,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":"Tools","price":3.5,"quantity":2,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_missing_records_member_is_a_bad_bodyAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":1,"totalRecords":1}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_null_records_member_is_a_bad_bodyAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":1,"totalRecords":1,"records":null}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 0), result);
    }

    [Fact]
    public async Task A_null_record_is_invalidAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":1,"totalRecords":1,"records":[null]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.InvalidRecord, 1, 0, 0), result);
    }

    [Fact]
    public async Task A_missing_id_record_member_is_a_bad_bodyAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":1,"totalRecords":1,"records":[{"name":"Bolt","category":"Tools","price":3.5,"quantity":2,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_null_id_record_member_is_loadedAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":1,"totalRecords":1,"records":[{"id":null,"name":"Bolt","category":"Tools","price":3.5,"quantity":2,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Null(((PageLoaded)result).Page.Records!.Single()!.Id);
    }

    [Fact]
    public async Task A_missing_name_record_member_is_a_bad_bodyAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":1,"totalRecords":1,"records":[{"id":7,"category":"Tools","price":3.5,"quantity":2,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_null_name_record_member_is_loadedAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":null,"category":"Tools","price":3.5,"quantity":2,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Null(((PageLoaded)result).Page.Records!.Single()!.Name);
    }

    [Fact]
    public async Task A_missing_category_record_member_is_a_bad_bodyAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","price":3.5,"quantity":2,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_null_category_record_member_is_loadedAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":null,"price":3.5,"quantity":2,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Null(((PageLoaded)result).Page.Records!.Single()!.Category);
    }

    [Fact]
    public async Task A_missing_price_record_member_is_a_bad_bodyAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":"Tools","quantity":2,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_null_price_record_member_is_loadedAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":"Tools","price":null,"quantity":2,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Null(((PageLoaded)result).Page.Records!.Single()!.Price);
    }

    [Fact]
    public async Task A_missing_quantity_record_member_is_a_bad_bodyAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":"Tools","price":3.5,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_null_quantity_record_member_is_loadedAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":"Tools","price":3.5,"quantity":null,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Null(((PageLoaded)result).Page.Records!.Single()!.Quantity);
    }

    [Fact]
    public async Task A_missing_lastUpdated_record_member_is_a_bad_bodyAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":"Tools","price":3.5,"quantity":2}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_null_lastUpdated_record_member_is_loadedAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":"Tools","price":3.5,"quantity":2,"lastUpdated":null}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Null(((PageLoaded)result).Page.Records!.Single()!.LastUpdated);
    }

    [Fact]
    public async Task A_400_and_a_500_are_each_an_upstream_status_that_keeps_the_statusAsync()
    {
        using var handler = new ScriptedHandler(Answers.Status(HttpStatusCode.BadRequest));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var refused = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.UpstreamStatus, 1, 0, 400), refused);
        using var handler2 = new ScriptedHandler(Answers.Status(HttpStatusCode.InternalServerError), Answers.Status(HttpStatusCode.InternalServerError), Answers.Status(HttpStatusCode.InternalServerError));
        using var client2 = UpstreamClientChecks.Client(handler2, header: Clients.Header);
        var broken = await new RecordsClient(client2).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.UpstreamStatus, 1, 0, 500), broken);
    }

    [Fact]
    public async Task A_json_body_labelled_as_plain_text_is_checked_like_any_otherAsync()
    {
        using var handler = new ScriptedHandler(BrokenAnswers.MediaType("{\"page\":1,\"pageSize\":2,\"totalPages\":0,\"totalRecords\":0,\"records\":[]}", "text/plain"), BrokenAnswers.MediaType("<html>oops</html>", "text/html"));
        using var httpClient = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var client = new RecordsClient(httpClient);
        Assert.True(await client.GetPageAsync(1, 2, CancellationToken.None) is PageLoaded);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), await client.GetPageAsync(1, 2, CancellationToken.None));
    }

    [Fact]
    public async Task An_unknown_page_member_is_a_bad_bodyAsync()
    {
        var body = """{"page":1,"pageSize":1,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":"Tools","price":3.595,"quantity":2,"lastUpdated":"2026-10-15T14:30:00Z"}],"unexpected":true}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 1, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task An_unknown_record_member_is_a_bad_bodyAsync()
    {
        var body = """{"page":1,"pageSize":1,"totalPages":1,"totalRecords":1,"records":[{"id":7,"name":"Bolt","category":"Tools","price":3.595,"quantity":2,"lastUpdated":"2026-10-15T14:30:00Z","unexpected":true}]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 1, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_number_sent_as_a_string_is_a_bad_bodyAsync()
    {
        using var handler = new ScriptedHandler(Answers.JsonText("{\"page\":1,\"pageSize\":2,\"totalPages\":0,\"totalRecords\":\"0\",\"records\":[]}"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_PascalCase_property_name_is_a_bad_bodyAsync()
    {
        using var handler = new ScriptedHandler(Answers.JsonText("{\"Page\":1,\"pageSize\":2,\"totalPages\":0,\"totalRecords\":0,\"records\":[]} "));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_quoted_page_number_is_a_bad_bodyAsync()
    {
        using var handler = new ScriptedHandler(Answers.JsonText("{\"page\":\"1\",\"pageSize\":2,\"totalPages\":0,\"totalRecords\":0,\"records\":[]} "));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_collector_over_the_real_client_rejects_totals_that_changeAsync()
    {
        using var handler = new ScriptedHandler(Answers.Json(Sample.Page(1, 2, 2, 3, Sample.Valid(1), Sample.Valid(2))), Answers.Json(Sample.Page(2, 2, 2, 4, Sample.Valid(3))));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new InventoryCollector(new RecordsClient(client), new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.PageMismatch, 2, 0, 0), result);
    }

    [Fact]
    public async Task A_transport_error_is_unreachableAsync()
    {
        using var handler = new ScriptedHandler(Answers.Fail(), Answers.Fail(), Answers.Fail());
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var failed = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.UpstreamUnreachable, 1, 0, 0, "HttpRequestException"), failed);
        using var handler2 = new ScriptedHandler(UpstreamAnswers.CutOff(), UpstreamAnswers.CutOff(), UpstreamAnswers.CutOff());
        using var client2 = UpstreamClientChecks.Client(handler2, header: Clients.Header);
        var cut = await new RecordsClient(client2).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.UpstreamUnreachable, 1, 0, 0, "HttpRequestException"), cut);
    }

    [Fact]
    public async Task A_single_failure_below_minimum_throughput_keeps_the_circuit_closedAsync()
    {
        using var handler = new ScriptedHandler(Answers.Fail(), Answers.Json(Sample.Page(1, 2, 0, 0)), Answers.Json(Sample.Page(1, 2, 0, 0)));
        using var httpClient = UpstreamClientChecks.Client(handler, circuitMinimumThroughput: 2, header: Clients.Header);
        var client = new RecordsClient(httpClient);
        var first = await client.GetPageAsync(1, 2, CancellationToken.None);
        Assert.True(first is PageLoaded);
        Assert.Equal(2, handler.Used);
        var next = await client.GetPageAsync(1, 2, CancellationToken.None);
        Assert.True(next is PageLoaded);
        Assert.Equal(3, handler.Used);
    }

    [Fact]
    public async Task The_call_that_opens_the_circuit_is_unreachableAsync()
    {
        using var handler = new ScriptedHandler(Answers.Fail(), Answers.Fail());
        using var httpClient = UpstreamClientChecks.Client(handler, circuitMinimumThroughput: 2, header: Clients.Header);
        var client = new RecordsClient(httpClient);
        var opening = await client.GetPageAsync(1, 2, CancellationToken.None);
        Assert.True(opening is CollectFailed { Problem: Problem.UpstreamUnreachable });
        Assert.Equal(2, handler.Used);
    }

    [Fact]
    public async Task A_open_circuit_is_unreachableAsync()
    {
        using var handler = new ScriptedHandler(Answers.Fail(), Answers.Fail());
        using var httpClient = UpstreamClientChecks.Client(handler, circuitMinimumThroughput: 2, header: Clients.Header);
        var client = new RecordsClient(httpClient);
        var opening = await client.GetPageAsync(1, 2, CancellationToken.None);
        var next = await client.GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.UpstreamUnreachable, 1, 0, 0, "BrokenCircuitException"), next);
        Assert.Equal(2, handler.Used);
    }

    [Fact]
    public async Task A_body_that_is_not_json_is_a_bad_body_and_is_not_retriedAsync()
    {
        using var handler = new ScriptedHandler(Answers.JsonText("<html>oops</html>"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_malformed_200_body_is_attempted_onceAsync()
    {
        using var handler = new ScriptedHandler(Answers.JsonText("<html>oops</html>"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
        Assert.Equal(1, handler.Used);
    }

    [Fact]
    public async Task A_body_in_an_unknown_charset_is_a_bad_bodyAsync()
    {
        using var handler = new ScriptedHandler(BrokenAnswers.Charset("{}", "unknown-encoding"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_valid_page_in_an_unknown_charset_is_a_bad_bodyAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":0,"totalRecords":0,"records":[]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body), BrokenAnswers.Charset(body, "unknown-encoding"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var subject = new RecordsClient(client);
        Assert.True(await subject.GetPageAsync(1, 2, CancellationToken.None) is PageLoaded);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), await subject.GetPageAsync(1, 2, CancellationToken.None));
    }

    [Fact]
    public async Task A_body_in_a_disabled_charset_is_a_bad_bodyAsync()
    {
        using var handler = new ScriptedHandler(BrokenAnswers.Charset("{}", "utf-7"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_valid_page_in_a_disabled_charset_is_a_bad_bodyAsync()
    {
        var body = """{"page":1,"pageSize":2,"totalPages":0,"totalRecords":0,"records":[]}""";
        using var handler = new ScriptedHandler(Answers.JsonText(body), BrokenAnswers.Charset(body, "utf-7"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var subject = new RecordsClient(client);
        Assert.True(await subject.GetPageAsync(1, 2, CancellationToken.None) is PageLoaded);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), await subject.GetPageAsync(1, 2, CancellationToken.None));
    }

    [Fact]
    public async Task A_field_sent_twice_in_different_case_is_a_bad_bodyAsync()
    {
        using var handler = new ScriptedHandler(Answers.JsonText("{\"page\":1,\"pageSize\":2,\"totalPages\":2,\"totalRecords\":3,\"TOTALPAGES\":1,\"TOTALRECORDS\":1,\"records\":[]}"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_field_sent_twice_is_a_bad_bodyAsync()
    {
        using var handler = new ScriptedHandler(Answers.JsonText("{\"page\":1,\"pageSize\":2,\"totalPages\":0,\"totalPages\":0,\"totalRecords\":0,\"records\":[]}"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_request_over_the_concurrency_limit_is_saturatedAsync()
    {
        var gate = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var response = await Answers.Json(Sample.Page(1, 2, 0, 0))(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10));
        Func<CancellationToken, Task<HttpResponseMessage>> answer = token =>
        {
            entered.TrySetResult();
            return gate.Task.WaitAsync(TimeSpan.FromSeconds(10), token);
        };
        using var handler = new ScriptedHandler(answer);
        using var httpClient = UpstreamClientChecks.Client(handler, concurrencyLimit: 1, header: Clients.Header, timeProvider: new Microsoft.Extensions.Time.Testing.FakeTimeProvider());
        var client = new RecordsClient(httpClient);
        var first = client.GetPageAsync(1, 2, CancellationToken.None);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(1, handler.Used);
        var second = await client.GetPageAsync(1, 2, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(new CollectFailed(Problem.Saturated, 1, 0, 0, "RateLimiterRejectedException"), second);
        gate.SetResult(response);
        Assert.True(await first.WaitAsync(TimeSpan.FromSeconds(10)) is PageLoaded);
    }

    [Fact]
    public async Task A_json_null_body_is_a_bad_bodyAsync()
    {
        using var handler = new ScriptedHandler(Answers.JsonText("null"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task A_field_of_the_wrong_type_is_a_bad_bodyAsync()
    {
        using var handler = new ScriptedHandler(Answers.JsonText("{\"page\":\"one\",\"pageSize\":2,\"totalPages\":0,\"totalRecords\":0,\"records\":[]}"));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var result = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.BadBody, 1, 0, 200), result);
    }

    [Fact]
    public async Task The_callers_cancellation_passes_throughAsync()
    {
        using var handler = new ScriptedHandler(Answers.Json(Sample.Page(1, 2, 0, 0)));
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        await Assert.ThrowsAsync<TaskCanceledException>(() => new RecordsClient(client).GetPageAsync(1, 2, new CancellationToken(true)));
    }

    [Fact]
    public async Task A_timeout_or_a_cancellation_the_caller_did_not_ask_for_is_a_timeoutAsync()
    {
        using var handler = new ScriptedHandler(Answers.Hang(), Answers.Hang(), Answers.Hang());
        using var client = UpstreamClientChecks.Client(handler, header: Clients.Header);
        var hung = await new RecordsClient(client).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.UpstreamTimeout, 1, 0, 0, "TimeoutRejectedException"), hung);
        using var handler2 = new ScriptedHandler(token => Task.FromException<HttpResponseMessage>(new TaskCanceledException()));
        using var client2 = UpstreamClientChecks.Client(handler2, header: Clients.Header);
        var cancelled = await new RecordsClient(client2).GetPageAsync(1, 2, CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.UpstreamTimeout, 1, 0, 0, "TaskCanceledException"), cancelled);
    }

    [Fact]
    public async Task Page_limits_hold_on_both_sidesAsync()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => new RecordsClient(UpstreamClientChecks.Client(new ScriptedHandler(Answers.Status(HttpStatusCode.BadRequest)), header: Clients.Header)).GetPageAsync(0, 1, CancellationToken.None));
        Assert.True(await Record.ExceptionAsync(async () => await new RecordsClient(UpstreamClientChecks.Client(new ScriptedHandler(Answers.Status(HttpStatusCode.BadRequest)), header: Clients.Header)).GetPageAsync(1, 1, CancellationToken.None)) is null);
    }

    [Fact]
    public async Task PageSize_limits_hold_on_both_sidesAsync()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => new RecordsClient(UpstreamClientChecks.Client(new ScriptedHandler(Answers.Status(HttpStatusCode.BadRequest)), header: Clients.Header)).GetPageAsync(1, (PageRules.MinPageSize) - 1, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => new RecordsClient(UpstreamClientChecks.Client(new ScriptedHandler(Answers.Status(HttpStatusCode.BadRequest)), header: Clients.Header)).GetPageAsync(1, (PageRules.MaxPageSize) + 1, CancellationToken.None));
        Assert.True(await Record.ExceptionAsync(async () => await new RecordsClient(UpstreamClientChecks.Client(new ScriptedHandler(Answers.Status(HttpStatusCode.BadRequest)), header: Clients.Header)).GetPageAsync(1, PageRules.MinPageSize, CancellationToken.None)) is null);
        Assert.True(await Record.ExceptionAsync(async () => await new RecordsClient(UpstreamClientChecks.Client(new ScriptedHandler(Answers.Status(HttpStatusCode.BadRequest)), header: Clients.Header)).GetPageAsync(1, PageRules.MaxPageSize, CancellationToken.None)) is null);
    }
}
