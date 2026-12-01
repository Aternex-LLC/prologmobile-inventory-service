using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Inventory.Api;
using Inventory.Mock;
using Inventory.Tests;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace Inventory.Tests;

public sealed class ApiServersHttpTests
{
    [Fact]
    public async Task The_endpoint_serves_the_complete_mock_dataset_over_real_httpAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:RecordCount=60");
        await using var api = await ApiServers.StartApiAsync(mock);
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        var text = await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(MockCatalog.Records(60).Where(record => record.Quantity > 0).Select(record => record.Id!.Value).Order().ToArray(), JsonSerializer.Deserialize<InventoryResponse>(text, JsonSerializerOptions.Web)!.Categories.SelectMany(category => category.Items).Select(item => item.Id).Order().ToArray());
        Assert.True(text.Contains("{\"categories\":[{\"category\":\"ELECTRONICS\",\"totalInventoryValue\":", StringComparison.Ordinal));
        Assert.True(text.Contains("\"availableRecordCount\":", StringComparison.Ordinal));
        Assert.True(text.Contains("\"totalInventoryValueDisplay\":\"$", StringComparison.Ordinal));
        Assert.True(text.Contains("\"priceDisplay\":\"$", StringComparison.Ordinal));
        var body = JsonSerializer.Deserialize<InventoryResponse>(text, JsonSerializerOptions.Web)!;
        Assert.Equal(body.Categories.Count + body.Categories.Sum(category => category.Items.Count) + body.ExcludedItems.Count, Wire.MoneyFieldsWithPlaces(text, 3));
        var timestampFields = System.Text.RegularExpressions.Regex.Count(text, "\"lastUpdated\":");
        var utcTimestamps = System.Text.RegularExpressions.Regex.Count(text, "\"lastUpdated\":\"[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(\\.[0-9]{1,7})?Z\"");
        Assert.Equal(body.Categories.Count + body.Categories.Sum(category => category.Items.Count) + body.ExcludedItems.Count, timestampFields);
        Assert.Equal(timestampFields, utcTimestamps);
        Assert.True(text.Contains("\"mostRecentlyUpdated\":{\"id\":", StringComparison.Ordinal));
        Assert.True(text.Contains("\"items\":[{\"id\":", StringComparison.Ordinal));
        Assert.True(text.Contains("\"excludedItems\":[{\"id\":", StringComparison.Ordinal));
        Assert.Equal(14, body.ExcludedItems.Count);
        Assert.Equal(new[] { 1005, 1010, 1015, 1020, 1023, 1025, 1030, 1035, 1040, 1045, 1046, 1050, 1055, 1060 }.Select(id => (id, "Quantity is zero")).ToArray(), body.ExcludedItems.Select(item => (item.Id, item.Reason)).OrderBy(entry => entry.Id).ToArray());
        var records = MockCatalog.Records(60);
        var expectedValues = new[] { ("ELECTRONICS", "938.235"), ("FURNITURE", "955.660"), ("GROCERY", "1075.200"), ("OFFICE", "994.855"), ("TOOLS", "918.885"), ("TOYS", "1000.590") };
        using var json = JsonDocument.Parse(text);
        Assert.Equal(expectedValues, json.RootElement.GetProperty("categories").EnumerateArray().Select(category => (category.GetProperty("category").GetString()!, category.GetProperty("totalInventoryValue").GetRawText())).OrderBy(entry => entry.Item1).ToArray());
        Assert.True(json.RootElement.GetProperty("excludedItems").EnumerateArray().All(item => item.GetProperty("price").GetRawText() == records.Single(record => record.Id == item.GetProperty("id").GetInt32()).Price!.Value.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public async Task One_fewer_than_the_required_max_pages_returns_a_problem_over_real_httpAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:RecordCount=60");
        await using var api = await ApiServers.StartApiAsync(mock, "--Collector:MaxPages=3");
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        using var problemDocument = JsonDocument.Parse(await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(40)));
        var problem = problemDocument.RootElement;
        Assert.Equal(Array.Empty<string>(), problem.EnumerateObject().Select(property => property.Name).Except(new[] { "type", "title", "status", "traceId", "problem" }).ToArray());
        Assert.Equal("TooManyPages", problem.GetProperty("problem").GetString());
    }

    [Fact]
    public async Task The_required_page_count_equal_to_max_pages_succeeds_over_real_httpAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:RecordCount=60");
        await using var api = await ApiServers.StartApiAsync(mock, "--Collector:MaxPages=4");
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Two_decimal_source_prices_are_written_with_two_places_over_real_httpAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:RecordCount=3");
        await using var api = await ApiServers.StartApiAsync(mock);
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        var text = await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(40));
        var body = JsonSerializer.Deserialize<InventoryResponse>(text, JsonSerializerOptions.Web)!;
        Assert.Equal(body.Categories.Count + body.Categories.Sum(category => category.Items.Count) + body.ExcludedItems.Count, Wire.MoneyFieldsWithPlaces(text, 2));
    }

    [Fact]
    public async Task A_three_decimal_source_price_is_written_with_three_places_over_real_httpAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:RecordCount=7");
        await using var api = await ApiServers.StartApiAsync(mock);
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        var text = await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(40));
        var body = JsonSerializer.Deserialize<InventoryResponse>(text, JsonSerializerOptions.Web)!;
        Assert.Equal(body.Categories.Count + body.Categories.Sum(category => category.Items.Count) + body.ExcludedItems.Count, Wire.MoneyFieldsWithPlaces(text, 3));
        Assert.True(text.Contains("\"price\":3.595,", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Mixed_source_price_scales_use_the_snapshot_places_over_real_httpAsync()
    {
        var records = """{"page":1,"pageSize":17,"totalPages":1,"totalRecords":3,"records":[{"id":1,"name":"Bolt","category":"Tools","price":3.595,"quantity":1,"lastUpdated":"2026-10-15T14:30:00Z"},{"id":2,"name":"Chair","category":"Furniture","price":2.5,"quantity":1,"lastUpdated":"2026-10-15T14:30:00Z"},{"id":3,"name":"Desk","category":"Furniture","price":2.5,"quantity":0,"lastUpdated":"2026-10-15T14:30:00Z"}]}""";
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/api/records", () => Results.Text(records, "application/json"));
        await upstream.StartAsync().WaitAsync(TimeSpan.FromSeconds(40));
        await using var api = await ApiServers.StartApiAsync(upstream);
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        var text = await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(5, Wire.MoneyFieldsWithPlaces(text, 3));
        Assert.True(text.Contains("\"price\":3.595,\"priceDisplay\":\"$3.595\"", StringComparison.Ordinal));
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Count(text, "\"price\":2\\.500,\"priceDisplay\":\"\\$2\\.500\""));
        Assert.True(text.Contains("\"totalInventoryValue\":3.595,\"totalInventoryValueDisplay\":\"$3.595\"", StringComparison.Ordinal));
        Assert.True(text.Contains("\"totalInventoryValue\":2.500,\"totalInventoryValueDisplay\":\"$2.500\"", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_page_that_fails_once_is_retried_and_the_answer_is_completeAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:RecordCount=7", "--Mock:FailOncePages=1");
        await using var api = await ApiServers.StartApiAsync(mock);
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(6, (await response.Content.ReadFromJsonAsync<InventoryResponse>().WaitAsync(TimeSpan.FromSeconds(10)))!.Categories.Sum(category => category.AvailableRecordCount));
        var configured = mock.App.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<Inventory.Mock.MockOptions>>();
        Assert.True(new Inventory.Mock.FaultPlan(configured).ShouldFail(1));
        Assert.False(mock.App.Services.GetRequiredService<Inventory.Mock.IFaultPlan>().ShouldFail(1));
        using var verification = await Calls.MockGetAsync(mock, "?page=1").WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(HttpStatusCode.OK, verification.StatusCode);
    }

    [Fact]
    public async Task A_page_that_always_fails_gives_a_502_problemAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:RecordCount=60", "--Mock:FailPages=2");
        await using var api = await ApiServers.StartApiAsync(mock);
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        using var problemDocument = JsonDocument.Parse(await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(40)));
        var problem = problemDocument.RootElement;
        Assert.Equal(Array.Empty<string>(), problem.EnumerateObject().Select(property => property.Name).Except(new[] { "type", "title", "status", "traceId", "problem" }).ToArray());
        Assert.Equal("UpstreamStatus", problem.GetProperty("problem").GetString());
    }

    [Fact]
    public async Task A_wrong_key_gives_a_502_upstream_status_problemAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:ApiKey=other-key");
        await using var api = await ApiServers.StartApiAsync(mock);
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        using var problemDocument = JsonDocument.Parse(await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(40)));
        var problem = problemDocument.RootElement;
        Assert.Equal(Array.Empty<string>(), problem.EnumerateObject().Select(property => property.Name).Except(new[] { "type", "title", "status", "traceId", "problem" }).ToArray());
        Assert.Equal("UpstreamStatus", problem.GetProperty("problem").GetString());
    }

    [Fact]
    public async Task An_unreachable_upstream_gives_a_502_problemAsync()
    {
        using var socket = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp);
        socket.Bind(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, 0));
        var port = ((System.Net.IPEndPoint)socket.LocalEndPoint!).Port;
        await using var api = await ApiServers.StartApiAsync(new Uri($"http://127.0.0.1:{port}/"));
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        using var problemDocument = JsonDocument.Parse(await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(40)));
        var problem = problemDocument.RootElement;
        Assert.Equal(Array.Empty<string>(), problem.EnumerateObject().Select(property => property.Name).Except(new[] { "type", "title", "status", "traceId", "problem" }).ToArray());
    }

    [Fact]
    public async Task A_missing_api_key_stops_the_service_at_startAsync()
    {
        await using var app = ApiServers.CreateApi(new Uri("http://127.0.0.1:9/"), "--Upstream:ApiKey=");
        await Assert.ThrowsAsync<AggregateException>(() => app.StartAsync().WaitAsync(TimeSpan.FromSeconds(40)));
    }

    [Fact]
    public async Task The_health_endpoint_answers_healthyAsync()
    {
        await using var mock = await Servers.StartMockAsync();
        await using var api = await ApiServers.StartApiAsync(mock);
        using var response = await ApiCalls.GetPathAsync(api, Inventory.Api.Program.HealthRoute).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(40)));
    }

    [Fact]
    public async Task An_unexpected_exception_is_a_problem_response_without_its_details_over_real_httpAsync()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var app = ApiServers.CreateApi(new Uri("http://127.0.0.1:1/"));
        app.MapGet("/fails", (Func<string>)(() => throw new InvalidOperationException("internal-detail-7")));
        await app.StartAsync(cancellation.Token).WaitAsync(TimeSpan.FromSeconds(40));
        using var client = new HttpClient();
        using var response = await client.GetAsync(new Uri(app.Urls.First() + "/fails"), cancellation.Token).WaitAsync(TimeSpan.FromSeconds(40));
        var body = await response.Content.ReadAsStringAsync(cancellation.Token).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.True(!body.Contains("internal-detail-7", StringComparison.Ordinal));
        Assert.True(!body.Contains("InvalidOperationException", StringComparison.Ordinal));
        using var problemJson = JsonDocument.Parse(body);
        Assert.Equal(nameof(Problem.UnexpectedError), problemJson.RootElement.GetProperty("problem").GetString());
        Assert.Equal(new[] { "problem", "status", "title", "traceId", "type" }, problemJson.RootElement.EnumerateObject().Select(property => property.Name).Order().ToArray());
    }

    [Fact]
    public async Task An_exception_containing_upstream_failure_details_does_not_expose_them_over_real_httpAsync()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var app = ApiServers.CreateApi(new Uri("http://127.0.0.1:1/"));
        var collector = new FixedCollector(new CollectFailed(Problem.UpstreamStatus, 42, 31415, 503));
        app.MapGet("/failure-details", async () => { var failure = (CollectFailed)await collector.CollectAsync(CancellationToken.None); return failure is not null ? throw new InvalidOperationException($"page {failure.Page}, record id {failure.RecordId}, upstream status {failure.Status}") : Results.Ok(); });
        await app.StartAsync(cancellation.Token).WaitAsync(TimeSpan.FromSeconds(40));
        using var client = new HttpClient();
        using var response = await client.GetAsync(new Uri(app.Urls.First() + "/failure-details"), cancellation.Token).WaitAsync(TimeSpan.FromSeconds(40));
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellation.Token).WaitAsync(TimeSpan.FromSeconds(40)));
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal(new[] { "problem", "status", "title", "traceId", "type" }, json.RootElement.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.Equal(nameof(Problem.UnexpectedError), json.RootElement.GetProperty("problem").GetString());
        Assert.True(!json.RootElement.GetRawText().Contains("31415", StringComparison.Ordinal));
        Assert.True(!json.RootElement.TryGetProperty("page", out _));
        Assert.True(!json.RootElement.TryGetProperty("recordId", out _));
        Assert.True(!json.RootElement.TryGetProperty("upstreamStatus", out _));
    }

    [Fact]
    public async Task A_contextual_failure_exposes_only_standard_problem_fields_over_real_httpAsync()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var gate = new RefreshGate();
        await using var app = ApiServers.CreateApi(new Uri("http://127.0.0.1:1/"));
        var endpoint = Endpoints.Create(new FixedCollector(new CollectFailed(Problem.UpstreamUnreachable, 42, 31415, 503, "HttpRequestException")), gate);
        app.MapGet("/contextual-failure", () => endpoint.HandleAsync(CancellationToken.None));
        await app.StartAsync(cancellation.Token).WaitAsync(TimeSpan.FromSeconds(40));
        using var client = new HttpClient();
        using var response = await client.GetAsync(new Uri(app.Urls.First() + "/contextual-failure"), cancellation.Token).WaitAsync(TimeSpan.FromSeconds(40));
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellation.Token).WaitAsync(TimeSpan.FromSeconds(40)));
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal(new[] { "problem", "status", "title", "traceId", "type" }, json.RootElement.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.Equal(nameof(Problem.UpstreamUnreachable), json.RootElement.GetProperty("problem").GetString());
        Assert.True(!json.RootElement.GetRawText().Contains("31415", StringComparison.Ordinal));
        Assert.True(!json.RootElement.GetRawText().Contains("HttpRequestException", StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_error_body_holds_only_standard_fields_and_the_application_problem_code_over_real_httpAsync()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var app = ApiServers.CreateApi(new Uri("http://127.0.0.1:1/"));
        var secrets = new[] { "identifier-secret", "page-secret", "upstream-status-secret", "transport-secret", "exception-secret" };
        app.MapGet("/leaks", (Func<string>)(() => throw new InvalidOperationException(string.Join(" ", secrets), new HttpRequestException("transport-secret"))));
        await app.StartAsync(cancellation.Token).WaitAsync(TimeSpan.FromSeconds(40));
        using var client = new HttpClient();
        using var response = await client.GetAsync(new Uri(app.Urls.First() + "/leaks"), cancellation.Token).WaitAsync(TimeSpan.FromSeconds(40));
        var body = await response.Content.ReadAsStringAsync(cancellation.Token).WaitAsync(TimeSpan.FromSeconds(40));
        using var json = JsonDocument.Parse(body);
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(new[] { "problem", "status", "title", "traceId", "type" }, json.RootElement.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.Equal(nameof(Problem.UnexpectedError), json.RootElement.GetProperty("problem").GetString());
        Assert.Equal("An error occurred while processing your request.", json.RootElement.GetProperty("title").GetString());
        Assert.Equal(500, json.RootElement.GetProperty("status").GetInt32());
        Assert.Equal(Array.Empty<string>(), secrets.Where(secret => body.Contains(secret, StringComparison.Ordinal)).ToArray());
        Assert.True(!body.Contains(nameof(InvalidOperationException), StringComparison.Ordinal));
        Assert.True(!body.Contains(nameof(HttpRequestException), StringComparison.Ordinal));
    }

    [Fact]
    public async Task Test_client_wait_is_boundedAsync()
    {
        await using var server = new Servers(WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build());
        server.App.MapGet("/stall", async (HttpContext context) => await Task.Delay(Timeout.Infinite, context.RequestAborted));
        await server.App.StartAsync().WaitAsync(TimeSpan.FromSeconds(10));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var error = await Record.ExceptionAsync(() => ApiCalls.GetPathAsync(server, "/stall").WaitAsync(TimeSpan.FromSeconds(40)));
        Assert.True(error is TaskCanceledException);
        Assert.True(watch.Elapsed >= TimeSpan.FromSeconds(25));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(35));
    }

    [Fact]
    public async Task An_unreachable_upstream_returns_its_problem_codeAsync()
    {
        using var socket = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp);
        socket.Bind(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, 0));
        var port = ((System.Net.IPEndPoint)socket.LocalEndPoint!).Port;
        await using var api = await ApiServers.StartApiAsync(new Uri($"http://127.0.0.1:{port}/"));
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        using var document = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(10)));
        var problem = document.RootElement;
        Assert.Equal(System.Net.HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal(nameof(Problem.UpstreamUnreachable), problem.GetProperty("problem").GetString());
    }

    [Fact]
    public async Task An_upstream_problem_body_is_not_used_as_the_service_problem_codeAsync()
    {
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/api/records", () => Results.Json(new { problem = "UpstreamSecretCode" }, statusCode: 400));
        await upstream.StartAsync().WaitAsync(TimeSpan.FromSeconds(10));
        await using var api = await ApiServers.StartApiAsync(upstream);
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        using var document = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Equal(System.Net.HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal(nameof(Problem.UpstreamStatus), document.RootElement.GetProperty("problem").GetString());
        Assert.True(!document.RootElement.ToString().Contains("UpstreamSecretCode", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Requests_over_the_rate_limit_are_refused_with_429Async()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:RecordCount=3");
        await using var api = await ApiServers.StartApiAsync(mock, "--Host:RequestsPerMinute=1");
        using var first = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        using var second = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        using var third = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(System.Net.HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.TooManyRequests, second.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.TooManyRequests, third.StatusCode);
    }

    [Fact]
    public async Task Health_probes_do_not_consume_or_obey_the_inventory_rate_limitAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:RecordCount=3");
        await using var api = await ApiServers.StartApiAsync(mock, "--Host:RequestsPerMinute=1");
        using var healthBefore = await ApiCalls.GetPathAsync(api, Inventory.Api.Program.HealthRoute).WaitAsync(TimeSpan.FromSeconds(40));
        using var first = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        using var second = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        using var healthAfter = await ApiCalls.GetPathAsync(api, Inventory.Api.Program.HealthRoute).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(System.Net.HttpStatusCode.OK, healthBefore.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.TooManyRequests, second.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.OK, healthAfter.StatusCode);
    }

    [Fact]
    public async Task Health_probes_do_not_contact_upstreamAsync()
    {
        var calls = 0;
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/{**path}", () => { System.Threading.Interlocked.Increment(ref calls); return Results.StatusCode(503); });
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await upstream.StartAsync(cancellation.Token).WaitAsync(TimeSpan.FromSeconds(10));
        await using var api = await ApiServers.StartApiAsync(upstream);
        using var health = await ApiCalls.GetPathAsync(api, Inventory.Api.Program.HealthRoute).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(System.Net.HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(0, System.Threading.Volatile.Read(ref calls));
        using var inventory = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.True(System.Threading.Volatile.Read(ref calls) > 0);
    }

    [Fact]
    public async Task The_second_inventory_request_above_a_limit_of_one_is_refusedAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:RecordCount=3");
        await using var api = await ApiServers.StartApiAsync(mock, "--Host:RequestsPerMinute=1");
        using var first = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        using var second = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(System.Net.HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.TooManyRequests, second.StatusCode);
    }

    [Fact]
    public async Task An_out_of_range_page_size_stops_the_api_at_startAsync()
    {
        await using var app = ApiServers.CreateApi(new Uri("http://127.0.0.1:1/"), "--Collector:PageSize=26");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var error = await Record.ExceptionAsync(() => app.StartAsync(timeout.Token).WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.True(error is Microsoft.Extensions.Options.OptionsValidationException);
        Assert.True(error!.Message.Contains("PageSize", StringComparison.Ordinal));
        Assert.True(error.Message.Contains("between 1 and 25", StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_out_of_range_max_pages_stops_the_api_at_startAsync()
    {
        await using var app = ApiServers.CreateApi(new Uri("http://127.0.0.1:1/"), "--Collector:MaxPages=1000001");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var error = await Record.ExceptionAsync(() => app.StartAsync(timeout.Token).WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.True(error is Microsoft.Extensions.Options.OptionsValidationException);
        Assert.True(error!.Message.Contains("MaxPages", StringComparison.Ordinal));
        Assert.True(error.Message.Contains("between 1 and 1000000", StringComparison.Ordinal));
    }

    [Fact]
    public async Task CreateApi_configured_page_size_reaches_every_upstream_request_over_real_httpAsync()
    {
        var sizes = new System.Collections.Concurrent.ConcurrentBag<int>();
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/api/records", (HttpRequest request) => { var size = int.Parse(request.Query["pageSize"].ToString(), System.Globalization.CultureInfo.InvariantCulture); var page = int.Parse(request.Query["page"].ToString(), System.Globalization.CultureInfo.InvariantCulture); sizes.Add(size); return Results.Ok(MockCatalog.Page(MockCatalog.Records(35), page, size)); });
        await upstream.StartAsync().WaitAsync(TimeSpan.FromSeconds(40));
        await using var api = await ApiServers.StartApiAsync(upstream);
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new[] { 17, 17, 17 }, sizes.Order().ToArray());
    }

    [Fact]
    public async Task A_missing_upstream_api_key_reports_options_validation_at_startAsync()
    {
        await using var app = ApiServers.CreateApi(new Uri("http://127.0.0.1:9/"), "--Upstream:ApiKey=");
        var error = await Record.ExceptionAsync(() => app.StartAsync().WaitAsync(TimeSpan.FromSeconds(40)));
        Assert.True(error is AggregateException);
        var failures = ((AggregateException)error!).Flatten().InnerExceptions.OfType<Microsoft.Extensions.Options.OptionsValidationException>().Where(failure => failure.OptionsType == typeof(UpstreamOptions)).SelectMany(failure => failure.Failures);
        var keyFailure = failures.Any(failure => failure.Contains("ApiKey", StringComparison.Ordinal));
        Assert.True(keyFailure);
    }

    [Fact]
    public async Task Shipped_defaults_start_and_request_25_records_over_real_httpAsync()
    {
        var sizes = new System.Collections.Concurrent.ConcurrentBag<int>();
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/api/records", (HttpRequest request) => { var size = int.Parse(request.Query["pageSize"].ToString(), System.Globalization.CultureInfo.InvariantCulture); sizes.Add(size); return Results.Ok(MockCatalog.Page(MockCatalog.Records(3), 1, size)); });
        await upstream.StartAsync().WaitAsync(TimeSpan.FromSeconds(40));
        await using var api = new Servers(Inventory.Api.Program.CreateApp(["--urls=http://127.0.0.1:0", $"--Upstream:BaseUrl={upstream.Urls.First()}/", $"--Upstream:ApiKey={Servers.MockKey}"]));
        await api.App.StartAsync().WaitAsync(TimeSpan.FromSeconds(40));
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new[] { 25 }, sizes.ToArray());
    }

    [Fact]
    public async Task The_shipped_default_api_key_header_is_sent_over_real_httpAsync()
    {
        var keys = new System.Collections.Concurrent.ConcurrentBag<string>();
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/api/records", (HttpRequest request) => { keys.Add(request.Headers["X-Api-Key"].ToString()); return Results.Ok(MockCatalog.Page(MockCatalog.Records(3), 1, 25)); });
        await upstream.StartAsync().WaitAsync(TimeSpan.FromSeconds(40));
        await using var api = new Servers(Inventory.Api.Program.CreateApp(["--urls=http://127.0.0.1:0", $"--Upstream:BaseUrl={upstream.Urls.First()}/", $"--Upstream:ApiKey={Servers.MockKey}"]));
        await api.App.StartAsync().WaitAsync(TimeSpan.FromSeconds(40));
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new[] { Servers.MockKey }, keys.ToArray());
    }

    [Fact]
    public async Task CreateApi_rate_limit_admits_seven_and_rejects_the_next_requestAsync()
    {
        await using var mock = await Servers.StartMockAsync("--Mock:RecordCount=3");
        await using var api = await ApiServers.StartApiAsync(mock);
        var responses = new List<HttpStatusCode>();
        for (var i = 0; i < 8; i++)
        {
            using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
            responses.Add(response.StatusCode);
        }

        Assert.True(responses.Take(7).All(status => status == HttpStatusCode.OK));
        Assert.Equal(HttpStatusCode.TooManyRequests, responses[7]);
    }

    [Fact]
    public async Task CreateApi_collector_page_limit_accepts_900_and_rejects_901Async()
    {
        var requests = new System.Collections.Concurrent.ConcurrentBag<int>();
        var totalPages = 900;
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/api/records", (HttpRequest request) => { var page = int.Parse(request.Query["page"].ToString(), System.Globalization.CultureInfo.InvariantCulture); requests.Add(page); return page == 1 ? Results.Json(Sample.Page(1, 17, totalPages, 1, Sample.Valid(1))) : Results.StatusCode(400); });
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await upstream.StartAsync(timeout.Token).WaitAsync(TimeSpan.FromSeconds(10));
        await using var accepted = await ApiServers.StartApiAsync(upstream);
        using var atLimit = await ApiCalls.InventoryAsync(accepted).WaitAsync(TimeSpan.FromSeconds(10));
        using var acceptedBody = JsonDocument.Parse(await atLimit.Content.ReadAsStringAsync(timeout.Token).WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Equal(HttpStatusCode.BadGateway, atLimit.StatusCode);
        Assert.Equal(nameof(Problem.UpstreamStatus), acceptedBody.RootElement.GetProperty("problem").GetString());
        Assert.Equal(new[] { 1, 2 }, requests.Order().ToArray());
        requests.Clear();
        totalPages = 901;
        await using var rejected = await ApiServers.StartApiAsync(upstream);
        using var overLimit = await ApiCalls.InventoryAsync(rejected).WaitAsync(TimeSpan.FromSeconds(10));
        using var rejectedBody = JsonDocument.Parse(await overLimit.Content.ReadAsStringAsync(timeout.Token).WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Equal(HttpStatusCode.BadGateway, overLimit.StatusCode);
        Assert.Equal(nameof(Problem.TooManyPages), rejectedBody.RootElement.GetProperty("problem").GetString());
        Assert.Equal(new[] { 1 }, requests.ToArray());
    }

    [Fact]
    public async Task CreateApi_response_byte_limit_accepts_exactly_the_limit_and_rejects_one_moreAsync()
    {
        var body = "{\"page\":1,\"pageSize\":17,\"totalPages\":0,\"totalRecords\":0,\"records\":[]}";
        var length = 524288;
        var attempts = new System.Collections.Concurrent.ConcurrentBag<int>();
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/api/records", () => { attempts.Add(1); return Results.Text(body + new string(' ', length - body.Length), "application/json"); });
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await upstream.StartAsync(timeout.Token).WaitAsync(TimeSpan.FromSeconds(10));
        await using var accepted = await ApiServers.StartApiAsync(upstream);
        using var atLimit = await ApiCalls.InventoryAsync(accepted).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(HttpStatusCode.OK, atLimit.StatusCode);
        Assert.Single(attempts);
        attempts.Clear();
        length = 524289;
        await using var rejected = await ApiServers.StartApiAsync(upstream);
        using var overLimit = await ApiCalls.InventoryAsync(rejected).WaitAsync(TimeSpan.FromSeconds(10));
        using var problem = JsonDocument.Parse(await overLimit.Content.ReadAsStringAsync(timeout.Token).WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Equal(HttpStatusCode.BadGateway, overLimit.StatusCode);
        Assert.Equal(nameof(Problem.UpstreamUnreachable), problem.RootElement.GetProperty("problem").GetString());
        Assert.Equal(3, attempts.Count);
    }

    [Fact]
    public async Task A_stalled_upstream_body_times_out_over_real_httpAsync()
    {
        var attempts = new System.Collections.Concurrent.ConcurrentBag<int>();
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/api/records", async (HttpContext context) => { attempts.Add(1); context.Response.ContentType = "application/json"; await context.Response.StartAsync().WaitAsync(TimeSpan.FromSeconds(40)); await context.Response.Body.FlushAsync().WaitAsync(TimeSpan.FromSeconds(40)); try { await Task.Delay(TimeSpan.FromSeconds(10), context.RequestAborted); } catch (OperationCanceledException) { } });
        await upstream.StartAsync().WaitAsync(TimeSpan.FromSeconds(40));
        await using var api = await ApiServers.StartApiAsync(upstream, "--Upstream:AttemptTimeoutMs=300", "--Upstream:TotalTimeoutMs=5000");
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(10));
        using var problemDocument = JsonDocument.Parse(await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(40)));
        var problem = problemDocument.RootElement;
        Assert.Equal(HttpStatusCode.GatewayTimeout, response.StatusCode);
        Assert.Equal("UpstreamTimeout", problem.GetProperty("problem").GetString());
        Assert.Equal(3, attempts.Count);
    }

    [Fact]
    public async Task A_cut_off_upstream_body_is_retried_over_real_httpAsync()
    {
        var attempts = new System.Collections.Concurrent.ConcurrentBag<int>();
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/api/records", async (HttpContext context) => { attempts.Add(1); context.Response.ContentType = "application/json"; context.Response.ContentLength = 100; await context.Response.WriteAsync("{").WaitAsync(TimeSpan.FromSeconds(40)); await context.Response.Body.FlushAsync().WaitAsync(TimeSpan.FromSeconds(40)); context.Abort(); });
        await upstream.StartAsync().WaitAsync(TimeSpan.FromSeconds(40));
        await using var api = await ApiServers.StartApiAsync(upstream);
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(10));
        using var problemDocument = JsonDocument.Parse(await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(40)));
        var problem = problemDocument.RootElement;
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("UpstreamUnreachable", problem.GetProperty("problem").GetString());
        Assert.Equal(3, attempts.Count);
    }

    [Fact]
    public async Task An_unsized_oversized_upstream_body_is_retried_over_real_httpAsync()
    {
        var attempts = new System.Collections.Concurrent.ConcurrentBag<int>();
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/api/records", async (HttpContext context) => { attempts.Add(1); context.Response.ContentType = "application/json"; await context.Response.StartAsync().WaitAsync(TimeSpan.FromSeconds(40)); await context.Response.WriteAsync(new string(' ', 524289)).WaitAsync(TimeSpan.FromSeconds(40)); });
        await upstream.StartAsync().WaitAsync(TimeSpan.FromSeconds(40));
        await using var api = await ApiServers.StartApiAsync(upstream);
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(10));
        using var problemDocument = JsonDocument.Parse(await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(40)));
        var problem = problemDocument.RootElement;
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("UpstreamUnreachable", problem.GetProperty("problem").GetString());
        Assert.Equal(3, attempts.Count);
    }

    [Fact]
    public async Task A_malformed_upstream_body_is_not_retried_over_real_httpAsync()
    {
        var attempts = new System.Collections.Concurrent.ConcurrentBag<int>();
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/api/records", () => { attempts.Add(1); return Results.Text("{broken", "application/json"); });
        await upstream.StartAsync().WaitAsync(TimeSpan.FromSeconds(40));
        await using var api = await ApiServers.StartApiAsync(upstream);
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(10));
        using var problemDocument = JsonDocument.Parse(await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(40)));
        var problem = problemDocument.RootElement;
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("BadBody", problem.GetProperty("problem").GetString());
        Assert.True(attempts.Count is 1);
    }

    [Fact]
    public async Task CreateApi_concurrency_limit_admits_400_and_rejects_the_next_callAsync()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var arrivals = 0;
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/api/records", async () => { if (Interlocked.Increment(ref arrivals) == 400) entered.TrySetResult(); await release.Task.WaitAsync(TimeSpan.FromSeconds(30)); return Results.Json(Sample.Page(1, 17, 0, 0)); });
        await upstream.StartAsync().WaitAsync(TimeSpan.FromSeconds(40));
        await using var api = await ApiServers.StartApiAsync(upstream, "--Upstream:AttemptTimeoutMs=60000", "--Upstream:TotalTimeoutMs=600000");
        var client = api.App.Services.GetRequiredService<IRecordPageSource>();
        var pending = Enumerable.Range(0, 400).Select(_ => client.GetPageAsync(1, 17, CancellationToken.None)).ToArray();
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var overLimit = await client.GetPageAsync(1, 17, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(Problem.Saturated, Assert.IsType<CollectFailed>(overLimit).Problem);
        release.TrySetResult();
        var results = await Task.WhenAll(pending).WaitAsync(TimeSpan.FromSeconds(20));
        Assert.True(results.All(result => result is PageLoaded));
    }

    [Fact]
    public async Task Two_transient_failures_succeed_on_the_last_allowed_attemptAsync()
    {
        var attempts = new System.Collections.Concurrent.ConcurrentBag<int>();
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/api/records", (HttpRequest request) => { attempts.Add(1); var size = int.Parse(request.Query["pageSize"].ToString(), System.Globalization.CultureInfo.InvariantCulture); return attempts.Count <= 2 ? (IResult)Results.StatusCode(500) : Results.Ok(MockCatalog.Page(MockCatalog.Records(3), 1, size)); });
        await upstream.StartAsync().WaitAsync(TimeSpan.FromSeconds(40));
        await using var api = await ApiServers.StartApiAsync(upstream);
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(3, attempts.Count);
    }

    [Fact]
    public async Task Persistent_transient_failure_stops_after_two_retriesAsync()
    {
        var attempts = new System.Collections.Concurrent.ConcurrentBag<int>();
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/api/records", () => { attempts.Add(1); return Results.StatusCode(500); });
        await upstream.StartAsync().WaitAsync(TimeSpan.FromSeconds(40));
        await using var api = await ApiServers.StartApiAsync(upstream);
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal(3, attempts.Count);
    }

    [Fact]
    public async Task A_transient_failure_causes_a_second_real_http_attemptAsync()
    {
        var attempts = new System.Collections.Concurrent.ConcurrentBag<int>();
        await using var upstream = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0"]).Build();
        upstream.MapGet("/api/records", (HttpRequest request) => { attempts.Add(1); var size = int.Parse(request.Query["pageSize"].ToString(), System.Globalization.CultureInfo.InvariantCulture); return attempts.Count == 1 ? (IResult)Results.StatusCode(500) : Results.Ok(MockCatalog.Page(MockCatalog.Records(3), 1, size)); });
        await upstream.StartAsync().WaitAsync(TimeSpan.FromSeconds(40));
        await using var api = await ApiServers.StartApiAsync(upstream);
        using var response = await ApiCalls.InventoryAsync(api).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, attempts.Count);
    }

    [Fact]
    public async Task An_unexpected_exception_has_an_application_problem_code_over_real_httpAsync()
    {
        await using var mock = await Servers.StartMockAsync();
        await using var app = ApiServers.CreateApi(new Uri(mock.App.Urls.First() + "/"));
        app.MapGet("/fails", (Func<string>)(() => throw new InvalidOperationException("internal-detail-7")));
        await app.StartAsync().WaitAsync(TimeSpan.FromSeconds(40));
        using var client = new HttpClient();
        using var response = await client.GetAsync(new Uri(app.Urls.First() + "/fails")).WaitAsync(TimeSpan.FromSeconds(40));
        var body = await response.Content.ReadAsStringAsync().WaitAsync(TimeSpan.FromSeconds(40));
        using var json = JsonDocument.Parse(body);
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("UnexpectedError", json.RootElement.GetProperty("problem").GetString());
        Assert.True(!body.Contains("internal-detail-7", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_framework_problem_without_an_exception_has_no_unexpected_error_code_over_real_httpAsync()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var app = ApiServers.CreateApi(new Uri("http://127.0.0.1:1/"));
        app.MapGet("/missing", () => Results.Problem(statusCode: 404));
        await app.StartAsync(cancellation.Token).WaitAsync(TimeSpan.FromSeconds(40));
        using var client = new HttpClient();
        using var response = await client.GetAsync(new Uri(app.Urls.First() + "/missing"), cancellation.Token).WaitAsync(TimeSpan.FromSeconds(40));
        var body = await response.Content.ReadAsStringAsync(cancellation.Token).WaitAsync(TimeSpan.FromSeconds(40));
        using var json = JsonDocument.Parse(body);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.True(!json.RootElement.TryGetProperty("problem", out _));
    }
}
