using System.Net;
using System.Net.Http.Json;
using Inventory.Api;
using Inventory.Mock;
using Inventory.Tests;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using Xunit;

namespace Inventory.Tests;

public sealed class MockIntegrationHttpTests
{
    [Fact]
    public async Task Invalid_record_count_is_rejected_at_host_startAsync()
    {
        await Assert.ThrowsAsync<Microsoft.Extensions.Options.OptionsValidationException>(() => Servers.StartMockAsync("--Mock:ApiKey=key", "--Mock:RecordCount=-1").WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task Mock_get_with_a_null_key_omits_the_configured_headerAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:ApiKeyHeader=X-Other-Key");
        using var response = await Calls.MockGetAsync(mock, "", null, "X-Other-Key").WaitAsync(TimeSpan.FromSeconds(10));
        Assert.False(response.RequestMessage!.Headers.Contains("X-Other-Key"));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Mock_get_with_an_empty_key_sends_an_empty_headerAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:ApiKeyHeader=X-Other-Key");
        using var response = await Calls.MockGetAsync(mock, "", "", "X-Other-Key").WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(response.RequestMessage!.Headers.Contains("X-Other-Key"));
        Assert.Equal("", response.RequestMessage.Headers.GetValues("X-Other-Key").Single());
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Mock_get_rejects_an_invalid_header_nameAsync()
    {
        await using var mock = await Servers.StartMockAsync();
        await Assert.ThrowsAsync<ArgumentException>(() => GetWithInvalidHeaderAsync());

        async Task GetWithInvalidHeaderAsync()
        {
            using var response = await Calls.MockGetAsync(mock, "", Servers.MockKey, "Bad Header").WaitAsync(TimeSpan.FromSeconds(10));
        }
    }

    [Fact]
    public async Task Mock_get_builds_the_route_and_query_and_sends_the_optional_headerAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:RecordCount=7");
        using var empty = await Calls.MockGetAsync(mock, "").WaitAsync(TimeSpan.FromSeconds(10));
        using var query = await Calls.MockGetAsync(mock, "?page=2&pageSize=5").WaitAsync(TimeSpan.FromSeconds(10));
        using var noKey = await Calls.MockGetAsync(mock, "", null).WaitAsync(TimeSpan.FromSeconds(10));
        using var wrongHeader = await Calls.MockGetAsync(mock, "?", Servers.MockKey, "X-Other-Key").WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal("/api/records", empty.RequestMessage!.RequestUri!.AbsolutePath);
        Assert.Equal("", empty.RequestMessage.RequestUri.Query);
        Assert.Equal(Servers.MockKey, empty.RequestMessage.Headers.GetValues("X-Client-Key").Single());
        Assert.Equal("/api/records", query.RequestMessage!.RequestUri!.AbsolutePath);
        Assert.Equal("?page=2&pageSize=5", query.RequestMessage.RequestUri.Query);
        Assert.Equal(Servers.MockKey, query.RequestMessage.Headers.GetValues("X-Client-Key").Single());
        Assert.Equal(System.Net.HttpStatusCode.OK, empty.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.OK, query.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, noKey.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, wrongHeader.StatusCode);
    }

    [Fact]
    public async Task Invalid_fault_page_lists_stop_the_mock_at_startAsync()
    {
        await using var firstOwner = new Servers(Inventory.Mock.MockProgram.CreateMockApp(["--urls=http://127.0.0.1:0", "--Mock:ApiKey=k", "--Mock:FailPages=1,typo"]));
        var first = firstOwner.App;
        Assert.True((await Record.ExceptionAsync(() => first.StartAsync().WaitAsync(TimeSpan.FromSeconds(10)))).ToString().Contains("FailPages", StringComparison.Ordinal));
        await using var secondOwner = new Servers(Inventory.Mock.MockProgram.CreateMockApp(["--urls=http://127.0.0.1:0", "--Mock:ApiKey=k", "--Mock:FailOncePages=2,0"]));
        var second = secondOwner.App;
        Assert.True((await Record.ExceptionAsync(() => second.StartAsync().WaitAsync(TimeSpan.FromSeconds(10)))).ToString().Contains("FailOncePages", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_missing_key_stops_the_mock_at_startAsync()
    {
        await using var appOwner = new Servers(Inventory.Mock.MockProgram.CreateMockApp(["--urls=http://127.0.0.1:0", "--Mock:ApiKey="]));
        var app = appOwner.App;
        Assert.True((await Record.ExceptionAsync(() => app.StartAsync().WaitAsync(TimeSpan.FromSeconds(10)))).ToString().Contains("ApiKey", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Api_keys_with_line_breaks_stop_the_mock_at_startAsync()
    {
        await using var carriageReturnOwner = new Servers(Inventory.Mock.MockProgram.CreateMockApp(["--urls=http://127.0.0.1:0", "--Mock:ApiKey=a\rb"]));
        var carriageReturn = carriageReturnOwner.App;
        Assert.True((await Record.ExceptionAsync(() => carriageReturn.StartAsync().WaitAsync(TimeSpan.FromSeconds(10)))).ToString().Contains("ApiKey", StringComparison.Ordinal));
        await using var lineFeedOwner = new Servers(Inventory.Mock.MockProgram.CreateMockApp(["--urls=http://127.0.0.1:0", "--Mock:ApiKey=a\nb"]));
        var lineFeed = lineFeedOwner.App;
        Assert.True((await Record.ExceptionAsync(() => lineFeed.StartAsync().WaitAsync(TimeSpan.FromSeconds(10)))).ToString().Contains("ApiKey", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Client_key_rules_are_enforced_at_startAsync()
    {
        foreach (var setting in new[] { "--Mock:ApiKey=café", "--Mock:ApiKey=a\tb", "--Mock:ApiKeyHeader=Content-Type", "--Mock:ApiKeyHeader=Content-Length", "--Mock:ApiKeyHeader=Max-Forwards" })
        {
            await using var appOwner = new Servers(Inventory.Mock.MockProgram.CreateMockApp(["--urls=http://127.0.0.1:0", "--Mock:ApiKey=k", setting]));
            var app = appOwner.App;
            Assert.True((await Record.ExceptionAsync(() => app.StartAsync().WaitAsync(TimeSpan.FromSeconds(10)))) is not null);
        }
    }

    [Fact]
    public async Task An_empty_key_header_name_stops_the_mock_at_startAsync()
    {
        await using var appOwner = new Servers(Inventory.Mock.MockProgram.CreateMockApp(["--urls=http://127.0.0.1:0", "--Mock:ApiKey=k", "--Mock:ApiKeyHeader="]));
        var app = appOwner.App;
        Assert.True((await Record.ExceptionAsync(() => app.StartAsync().WaitAsync(TimeSpan.FromSeconds(10)))).ToString().Contains("ApiKeyHeader", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_key_header_name_that_is_not_an_http_token_stops_the_mock_at_startAsync()
    {
        await using var appOwner = new Servers(Inventory.Mock.MockProgram.CreateMockApp(["--urls=http://127.0.0.1:0", "--Mock:ApiKey=k", "--Mock:ApiKeyHeader=X Api Key"]));
        var app = appOwner.App;
        Assert.True((await Record.ExceptionAsync(() => app.StartAsync().WaitAsync(TimeSpan.FromSeconds(10)))).ToString().Contains("ApiKeyHeader", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Data_annotations_are_validated_when_the_mock_startsAsync()
    {
        await using var owner = new Servers(Inventory.Mock.MockProgram.CreateMockApp(["--urls=http://127.0.0.1:0", "--Mock:ApiKey=k", "--Mock:RecordCount=1000001"]));
        await Assert.ThrowsAsync<Microsoft.Extensions.Options.OptionsValidationException>(() => owner.App.StartAsync().WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task A_record_count_above_the_limit_stops_the_mock_at_startAsync()
    {
        await using var appOwner = new Servers(Inventory.Mock.MockProgram.CreateMockApp(["--urls=http://127.0.0.1:0", "--Mock:ApiKey=k", "--Mock:RecordCount=1000001"]));
        var app = appOwner.App;
        Assert.True((await Record.ExceptionAsync(() => app.StartAsync().WaitAsync(TimeSpan.FromSeconds(10)))).ToString().Contains("RecordCount", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_valid_request_returns_the_page_with_its_totalsAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:RecordCount=7");
        using var response = await Calls.MockGetAsync(mock, "?page=2&pageSize=5").WaitAsync(TimeSpan.FromSeconds(10));
        var page = await response.Content.ReadFromJsonAsync<RecordPage>().WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(2, page!.Records!.Count);
        Assert.Equal((2, 5), (page.Page, page.PageSize));
        Assert.Equal(2, page.TotalPages);
        Assert.Equal(7, page.TotalRecords);
    }

    [Fact]
    public async Task An_empty_catalog_is_served_with_zero_totalsAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:RecordCount=0");
        using var response = await Calls.MockGetAsync(mock, "?page=1&pageSize=5").WaitAsync(TimeSpan.FromSeconds(10));
        var page = await response.Content.ReadFromJsonAsync<RecordPage>().WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal((1, 5, 0, 0, 0), (page!.Page, page.PageSize, page.Records!.Count, page.TotalPages, page.TotalRecords));
    }

    [Fact]
    public async Task A_large_page_past_the_end_is_emptyAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:RecordCount=7");
        using var response = await Calls.MockGetAsync(mock, "?page=2147483647&pageSize=25").WaitAsync(TimeSpan.FromSeconds(10));
        var page = await response.Content.ReadFromJsonAsync<RecordPage>().WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal((2147483647, 25, 0, 1, 7), (page!.Page, page.PageSize, page.Records!.Count, page.TotalPages, page.TotalRecords));
    }

    [Fact]
    public async Task Defaults_are_page_one_of_twentyAsync()
    {
        await using var mock = await Servers.StartMockAsync();
        using var response = await Calls.MockGetAsync(mock, "").WaitAsync(TimeSpan.FromSeconds(10));
        var page = await response.Content.ReadFromJsonAsync<RecordPage>().WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal((1, 20, 20, 8, 157), (page!.Page, page.PageSize, page.Records!.Count, page.TotalPages, page.TotalRecords));
    }

    [Fact]
    public async Task A_missing_key_header_is_a_401Async()
    {
        await using var mock = await Servers.StartMockAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, await Calls.MockStatusAsync(mock, "?page=1", null).WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task An_empty_configured_key_stops_the_mock_at_startAsync()
    {
        await using var appOwner = new Servers(Inventory.Mock.MockProgram.CreateMockApp(["--urls=http://127.0.0.1:0", "--Mock:ApiKey="]));
        var app = appOwner.App;
        Assert.True((await Record.ExceptionAsync(() => app.StartAsync().WaitAsync(TimeSpan.FromSeconds(10)))).ToString().Contains("ApiKey", StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_empty_key_is_a_401Async()
    {
        await using var mock = await Servers.StartMockAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, await Calls.MockStatusAsync(mock, "?page=1", "").WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task A_wrong_key_is_a_401Async()
    {
        await using var mock = await Servers.StartMockAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, await Calls.MockStatusAsync(mock, "?page=1", "wrong").WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task The_configured_key_and_header_are_the_ones_checkedAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:ApiKey=other-key", "--Mock:ApiKeyHeader=X-Other-Key");
        Assert.Equal(HttpStatusCode.OK, await Calls.MockStatusAsync(mock, "?page=1", "other-key", "X-Other-Key").WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Equal(HttpStatusCode.Unauthorized, await Calls.MockStatusAsync(mock, "?page=1", "other-key").WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Equal(HttpStatusCode.Unauthorized, await Calls.MockStatusAsync(mock, "?page=1").WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task A_page_set_to_fail_always_answers_500_every_timeAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:FailPages=2");
        Assert.Equal(HttpStatusCode.InternalServerError, await Calls.MockStatusAsync(mock, "?page=2").WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Equal(HttpStatusCode.InternalServerError, await Calls.MockStatusAsync(mock, "?page=2").WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Equal(HttpStatusCode.OK, await Calls.MockStatusAsync(mock, "?page=1").WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task A_negative_record_count_stops_the_mock_at_startAsync()
    {
        await using var appOwner = new Servers(Inventory.Mock.MockProgram.CreateMockApp(["--urls=http://127.0.0.1:0", "--Mock:ApiKey=k", "--Mock:RecordCount=-1"]));
        var app = appOwner.App;
        Assert.True((await Record.ExceptionAsync(() => app.StartAsync().WaitAsync(TimeSpan.FromSeconds(10)))).ToString().Contains("RecordCount", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_page_or_size_out_of_range_is_a_400Async()
    {
        await using var mock = await Servers.StartMockAsync();
        Assert.Equal(HttpStatusCode.BadRequest, await Calls.MockStatusAsync(mock, "?page=0").WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Equal(HttpStatusCode.BadRequest, await Calls.MockStatusAsync(mock, "?page=1&pageSize=26").WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task A_page_set_to_fail_once_answers_500_then_200Async()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:FailOncePages=1");
        Assert.Equal(HttpStatusCode.InternalServerError, await Calls.MockStatusAsync(mock, "?page=1").WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Equal(HttpStatusCode.OK, await Calls.MockStatusAsync(mock, "?page=1").WaitAsync(TimeSpan.FromSeconds(10)));
    }
}
