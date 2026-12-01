using Inventory.Api;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace Inventory.Tests;

public sealed class InventoryEndpointTests
{
    [Fact]
    public void InventoryEndpoint_Route_is_inventory_categories()
    {
        Assert.Equal("/inventory/categories", InventoryEndpoint.Route);
    }

    [Fact]
    public async Task Failure_log_reports_absent_context_and_transport_messageAsync()
    {
        var logger = new ListLogger<InventoryEndpoint>();
        using var gate = new RefreshGate();
        var result = await Endpoints.Create(new FixedCollector(new CollectFailed(Problem.UpstreamUnreachable, 0, 0, 0, "socket")), gate, logger: logger).HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        var fields = logger.States.Single().ToDictionary(pair => pair.Key, pair => pair.Value);
        Assert.Null(fields["Page"]);
        Assert.Null(fields["RecordId"]);
        Assert.Null(fields["UpstreamStatus"]);
        Assert.Equal((object?)"socket", fields["Transport"]);
        Assert.Equal("The inventory could not be collected: UpstreamUnreachable, transport socket", logger.Messages.Single());
        Assert.True(result is ProblemHttpResult);
    }

    [Fact]
    public async Task An_empty_source_result_returns_a_controlled_problemAsync()
    {
        var endpoint = new InventoryEndpoint(new ListLogger<InventoryEndpoint>(), new EmptySnapshotSource());
        var result = (ProblemHttpResult)await endpoint.HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(500, result.StatusCode);
        Assert.Equal((object?)"UnexpectedError", result.ProblemDetails.Extensions["problem"]);
    }

    [Fact]
    public async Task A_null_source_result_returns_a_controlled_problemAsync()
    {
        var endpoint = new InventoryEndpoint(new ListLogger<InventoryEndpoint>(), new EmptySnapshotSource(true));
        var result = (ProblemHttpResult)await endpoint.HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(500, result.StatusCode);
        Assert.Equal((object?)"UnexpectedError", result.ProblemDetails.Extensions["problem"]);
    }

    [Fact]
    public async Task A_complete_dataset_is_summarized_by_categoryAsync()
    {
        using var gate = new RefreshGate();
        var endpoint = Endpoints.Create(new FixedCollector(new Collected([Sample.Item(1, "Tools", 2m, 3), Sample.Item(2, "Books", 1m, 0)])), gate);
        var result = await endpoint.HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal("$6.00", ((Ok<InventoryResponse>)result).Value!.Categories.Single().TotalInventoryValueDisplay);
    }

    [Fact]
    public async Task A_complete_dataset_groups_multiple_records_into_named_category_summariesAsync()
    {
        using var gate = new RefreshGate();
        var endpoint = Endpoints.Create(new FixedCollector(new Collected([Sample.Item(1, "TOOLS", 2m, 3), Sample.Item(2, "BOOKS", 4m, 2), Sample.Item(3, "TOOLS", 5m, 2)])), gate);
        var result = (Ok<InventoryResponse>)await endpoint.HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        var categories = result.Value!.Categories;
        Assert.Equal(new[] { "BOOKS", "TOOLS" }, categories.Select(category => category.Category).ToArray());
        Assert.Equal(new[] { 8m, 16m }, categories.Select(category => category.TotalInventoryValue).ToArray());
        Assert.Equal(new[] { 1, 2 }, categories.Select(category => category.AvailableRecordCount).ToArray());
        Assert.Equal(new[] { 2 }, categories[0].Items.Select(item => item.Id).ToArray());
        Assert.Equal(new[] { 1, 3 }, categories[1].Items.Select(item => item.Id).ToArray());
    }

    [Fact]
    public async Task A_three_decimal_source_price_is_displayed_at_three_places_by_the_endpointAsync()
    {
        using var gate = new RefreshGate();
        var endpoint = Endpoints.Create(new FixedCollector(new Collected([Sample.Item(1, "Tools", 3.595m, 2)])), gate);
        var result = (Ok<InventoryResponse>)await endpoint.HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        var category = result.Value!.Categories.Single();
        Assert.Equal("$7.190", category.TotalInventoryValueDisplay);
        Assert.Equal("$3.595", category.Items.Single().PriceDisplay);
    }

    [Fact]
    public async Task A_total_too_large_to_represent_is_a_502_problemAsync()
    {
        using var gate = new RefreshGate();
        var result = (ProblemHttpResult)await Endpoints.Create(new FixedCollector(new Collected([Sample.Item(1, "Tools", decimal.MaxValue, 2)])), gate).HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(502, result.StatusCode);
        Assert.Equal((object?)"ValueOverflow", result.ProblemDetails.Extensions["problem"]);
    }

    [Fact]
    public async Task An_overflow_log_has_no_page_record_or_upstream_statusAsync()
    {
        var logger = new ListLogger<InventoryEndpoint>();
        using var gate = new RefreshGate();
        var result = (ProblemHttpResult)await Endpoints.Create(new FixedCollector(new Collected([Sample.Item(1, "Tools", decimal.MaxValue, 2)])), gate, logger: logger).HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        var fields = logger.States.Single().ToDictionary(pair => pair.Key, pair => pair.Value);
        Assert.Equal((object?)Problem.ValueOverflow, fields["Problem"]);
        Assert.Null(fields["Page"]);
        Assert.Null(fields["RecordId"]);
        Assert.Null(fields["UpstreamStatus"]);
        Assert.Equal("The inventory could not be collected: ValueOverflow", logger.Messages.Single());
        Assert.Equal(502, result.StatusCode);
    }

    [Fact]
    public async Task A_snapshot_timeout_log_has_no_page_record_or_upstream_statusAsync()
    {
        var logger = new ListLogger<InventoryEndpoint>();
        using var gate = new RefreshGate();
        var result = (ProblemHttpResult)await Endpoints.Create(new FixedCollector(new CollectFailed(Problem.SnapshotTimeout, 0, 0, 0)), gate, logger: logger).HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        var fields = logger.States.Single().ToDictionary(pair => pair.Key, pair => pair.Value);
        Assert.Equal((object?)Problem.SnapshotTimeout, fields["Problem"]);
        Assert.Null(fields["Page"]);
        Assert.Null(fields["RecordId"]);
        Assert.Null(fields["UpstreamStatus"]);
        Assert.Equal("The inventory could not be collected: SnapshotTimeout", logger.Messages.Single());
        Assert.Equal(504, result.StatusCode);
    }

    [Fact]
    public async Task A_saturated_client_is_a_503_problemAsync()
    {
        using var gate = new RefreshGate();
        var result = await Endpoints.Create(new FixedCollector(new CollectFailed(Problem.Saturated, 1, 0, 0)), gate).HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(503, ((ProblemHttpResult)result).StatusCode);
    }

    [Fact]
    public async Task A_timeout_is_a_504_problemAsync()
    {
        using var gate = new RefreshGate();
        var result = await Endpoints.Create(new FixedCollector(new CollectFailed(Problem.UpstreamTimeout, 3, 0, 0)), gate).HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(504, ((ProblemHttpResult)result).StatusCode);
    }

    [Fact]
    public async Task A_failure_is_answered_with_the_code_only_and_logged_in_fullAsync()
    {
        var logger = new ListLogger<InventoryEndpoint>();
        using var gate = new RefreshGate();
        var result = (ProblemHttpResult)await Endpoints.Create(new FixedCollector(new CollectFailed(Problem.ConflictingRecord, 2, 17, 0)), gate, logger: logger).HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(502, result.StatusCode);
        Assert.True(result.ProblemDetails.Extensions.Keys.ToArray().SequenceEqual(new[] { "problem" }));
        Assert.Equal("The inventory could not be collected: ConflictingRecord at page 2, record 17", logger.Messages.Single());
    }

    [Fact]
    public async Task Non_contextual_failures_omit_even_positive_context_fieldsAsync()
    {
        var logger = new ListLogger<InventoryEndpoint>();
        using var gate = new RefreshGate();
        var result = await Endpoints.Create(new FixedCollector(new CollectFailed(Problem.ValueOverflow, 4, 9, 503)), gate, logger: logger).HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        var fields = logger.States.Single().ToDictionary(pair => pair.Key, pair => pair.Value);
        Assert.Null(fields["Page"]);
        Assert.Null(fields["RecordId"]);
        Assert.Null(fields["UpstreamStatus"]);
        Assert.True(result is ProblemHttpResult);
    }

    [Fact]
    public async Task A_failure_log_carries_structured_fieldsAsync()
    {
        var logger = new ListLogger<InventoryEndpoint>();
        using var gate = new RefreshGate();
        var result = await Endpoints.Create(new FixedCollector(new CollectFailed(Problem.UpstreamUnreachable, 4, 9, 503, "HttpRequestException")), gate, logger: logger).HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        var fields = logger.States.Single().ToDictionary(pair => pair.Key, pair => pair.Value);
        Assert.Equal((object?)Problem.UpstreamUnreachable, fields["Problem"]);
        Assert.Equal((object?)4, fields["Page"]);
        Assert.Equal((object?)9, fields["RecordId"]);
        Assert.Equal((object?)503, fields["UpstreamStatus"]);
        Assert.Equal((object?)"HttpRequestException", fields["Transport"]);
        Assert.True(((ProblemHttpResult)result).ProblemDetails.Extensions.Keys.ToArray().SequenceEqual(new[] { "problem" }));
    }

    [Fact]
    public async Task A_snapshot_past_its_deadline_is_a_504Async()
    {
        var time = new FakeTimeProvider();
        using var gate = new RefreshGate();
        var source = new SnapshotSource(Endpoints.Reader(new WaitingCollector()), SnapshotChecks.Cache(time, 0), gate, SnapshotChecks.Deadline(time, 90000));
        var pending = Task.Run(() => new InventoryEndpoint(new ListLogger<InventoryEndpoint>(), source).HandleAsync(CancellationToken.None));
        await Assert.ThrowsAsync<TimeoutException>(() => pending.WaitAsync(TimeSpan.FromMilliseconds(100)));
        time.Advance(TimeSpan.FromSeconds(89));
        Assert.False(pending.IsCompleted);
        time.Advance(TimeSpan.FromSeconds(1));
        var result = (ProblemHttpResult)await pending.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(504, result.StatusCode);
        Assert.Equal((object?)"SnapshotTimeout", result.ProblemDetails.Extensions["problem"]);
    }

    [Fact]
    public async Task Program_forwards_the_callers_cancellation_to_the_endpointAsync()
    {
        using var gate = new RefreshGate();
        var endpoint = Endpoints.Create(new WaitingCollector(), gate);
        var error = await Record.ExceptionAsync(() => Inventory.Api.Program.HandleAsync(endpoint, new CancellationToken(true)).WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.True(error is OperationCanceledException);
    }

    [Fact]
    public async Task The_callers_cancellation_is_not_reported_as_a_timeoutAsync()
    {
        using var gate = new RefreshGate();
        var error = await Record.ExceptionAsync(() => Endpoints.Create(new WaitingCollector(), gate).HandleAsync(new CancellationToken(true)).WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.True(error is OperationCanceledException);
    }

    [Fact]
    public async Task A_second_request_within_the_cache_window_is_answered_without_collectingAsync()
    {
        var time = new FakeTimeProvider();
        var collector = new FixedCollector(new Collected([Sample.Item(1, "Tools", 2m, 3)]));
        using var gate = new RefreshGate();
        var endpoint = Endpoints.Create(collector, gate, time, cacheSeconds: 45);
        var first = (Ok<InventoryResponse>)await endpoint.HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        var second = (Ok<InventoryResponse>)await endpoint.HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(1, collector.Calls);
        Assert.True(ReferenceEquals(first.Value, second.Value));
        Assert.Equal(6m, second.Value!.Categories.Single().TotalInventoryValue);
    }

    [Fact]
    public async Task Cache_is_used_at_44_seconds_and_refreshed_at_45_secondsAsync()
    {
        var time = new FakeTimeProvider();
        var collector = new FixedCollector(new Collected([Sample.Item(1, "Tools", 2m, 3)]));
        using var gate = new RefreshGate();
        var endpoint = Endpoints.Create(collector, gate, time, cacheSeconds: 45);
        var first = (Ok<InventoryResponse>)await endpoint.HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        time.Advance(TimeSpan.FromSeconds(44));
        var cached = (Ok<InventoryResponse>)await endpoint.HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(1, collector.Calls);
        Assert.True(ReferenceEquals(first.Value, cached.Value));
        time.Advance(TimeSpan.FromSeconds(1));
        var refreshed = (Ok<InventoryResponse>)await endpoint.HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(2, collector.Calls);
        Assert.False(ReferenceEquals(first.Value, refreshed.Value));
        Assert.Equal(6m, refreshed.Value!.Categories.Single().TotalInventoryValue);
    }

    [Fact]
    public async Task Cache_is_refreshed_after_45_secondsAsync()
    {
        var time = new FakeTimeProvider();
        var collector = new FixedCollector(new Collected([Sample.Item(1, "Tools", 2m, 3)]));
        using var gate = new RefreshGate();
        var endpoint = Endpoints.Create(collector, gate, time, cacheSeconds: 45);
        var first = (Ok<InventoryResponse>)await endpoint.HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        time.Advance(TimeSpan.FromSeconds(46));
        var refreshed = (Ok<InventoryResponse>)await endpoint.HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(2, collector.Calls);
        Assert.False(ReferenceEquals(first.Value, refreshed.Value));
        Assert.Equal(6m, refreshed.Value!.Categories.Single().TotalInventoryValue);
    }

    [Fact]
    public void Constructor_accepts_non_null_logger_and_source()
    {
        using var gate = new RefreshGate();
        var logger = new ListLogger<InventoryEndpoint>();
        var source = SnapshotChecks.Source(Endpoints.Reader(new FixedCollector(new Collected([]))), TimeProvider.System, 0, gate);
        Assert.True(new InventoryEndpoint(logger, source) is not null);
    }

    [Fact]
    public void Constructor_rejects_a_null_logger()
    {
        using var gate = new RefreshGate();
        var source = SnapshotChecks.Source(Endpoints.Reader(new FixedCollector(new Collected([]))), TimeProvider.System, 0, gate);
        Assert.Throws<ArgumentNullException>(() => new InventoryEndpoint(null!, source));
    }

    [Fact]
    public void New_InventoryEndpoint_new_ListLogger_InventoryEndpoint_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new InventoryEndpoint(new ListLogger<InventoryEndpoint>(), null!));
    }

    [Fact]
    public async Task Endpoint_failure_is_a_warning_without_an_exceptionAsync()
    {
        var logger = new ListLogger<InventoryEndpoint>();
        using var gate = new RefreshGate();
        var result = (ProblemHttpResult)await Endpoints.Create(new FixedCollector(new CollectFailed(Problem.ConflictingRecord, 2, 17, 0)), gate, logger: logger).HandleAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(502, result.StatusCode);
        Assert.Equal((object?)"ConflictingRecord", result.ProblemDetails.Extensions["problem"]);
        Assert.Equal(LogLevel.Warning, logger.Levels.Single());
        Assert.Null(logger.Exceptions.Single());
    }
}
