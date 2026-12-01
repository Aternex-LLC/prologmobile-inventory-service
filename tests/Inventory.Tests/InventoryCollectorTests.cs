using Inventory.Api;

namespace Inventory.Tests;

public sealed class InventoryCollectorTests
{
    [Fact]
    public async Task A_failed_crawl_waits_for_every_started_requestAsync()
    {
        var source = new DrainPageSource();
        var collecting = new InventoryCollector(source, new CollectorSettings(1, 3)).CollectAsync(CancellationToken.None);
        source.FailSecond();
        Assert.NotEqual(collecting, await Task.WhenAny(collecting, Task.Delay(100)));
        source.CompleteThird();
        Assert.Equal(new CollectFailed(Problem.UpstreamUnreachable, 2, 0, 0), (await collecting.WaitAsync(TimeSpan.FromSeconds(5))));
        Assert.True(source.ThirdCompleted);
    }

    [Fact]
    public async Task Production_collector_exercises_ledger_for_duplicate_recordsAsync()
    {
        var record = Sample.Valid(1);
        var source = new FakePageSource((page, size) => new PageLoaded(Sample.Page(1, 2, 1, 1, record, record)));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new[] { 1 }, Assert.IsType<Collected>(result).Items.Select(item => item.Id).ToArray());
    }

    [Fact]
    public async Task Collector_accepts_the_minimum_page_size_and_maximum_page_countAsync()
    {
        var source = Sample.Upstream([]);
        var result = await new InventoryCollector(source, new CollectorSettings(1, 1000000)).CollectAsync(CancellationToken.None);
        Assert.True(Assert.IsType<Collected>(result).Items.Count is 0);
        Assert.Equal(new[] { (1, 1) }, source.Requested.ToArray());
    }

    [Fact]
    public async Task Collector_crawls_all_pages_at_the_maximum_page_countAsync()
    {
        var record = Sample.Valid(1);
        var source = new FakePageSource((page, size) => new PageLoaded(page == 1 ? Sample.Page(page, size, 1000000, 1, record) : Sample.Page(page, size, 1000000, 1)));
        var result = await new InventoryCollector(source, new CollectorSettings(1, 1000000)).CollectAsync(CancellationToken.None);
        Assert.Equal(new[] { 1 }, Assert.IsType<Collected>(result).Items.Select(item => item.Id).ToArray());
        Assert.Equal(Enumerable.Range(1, 1000000).Select(page => (page, 1)).ToArray(), source.Requested.ToArray());
    }

    [Fact]
    public async Task Collector_accepts_the_maximum_page_size_and_minimum_page_countAsync()
    {
        var source = Sample.Upstream([]);
        var result = await new InventoryCollector(source, new CollectorSettings(25, 1)).CollectAsync(CancellationToken.None);
        Assert.True(Assert.IsType<Collected>(result).Items.Count is 0);
        Assert.Equal(new[] { (1, 25) }, source.Requested.ToArray());
    }

    [Fact]
    public async Task Later_pages_overlap_and_are_merged_in_page_orderAsync()
    {
        var source = new OverlappingPageSource();
        var result = await new InventoryCollector(source, new CollectorSettings(1, 100)).CollectAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(new[] { 1, 2, 3 }, Assert.IsType<Collected>(result).Items.Select(item => item.Id).ToArray());
        Assert.Equal(new[] { 1, 2, 3 }, source.Requested.ToArray());
    }

    [Fact]
    public async Task Every_page_is_requested_once_in_order_and_mergedAsync()
    {
        var source = Sample.Upstream(Sample.ValidRecords(5));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, Assert.IsType<Collected>(result).Items.Select(item => item.Id).ToArray());
        Assert.Equal(new[] { (1, 2), (2, 2), (3, 2) }, source.Requested.ToArray());
    }

    [Fact]
    public async Task An_empty_dataset_reads_only_page_oneAsync()
    {
        var source = Sample.Upstream([]);
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.True(Assert.IsType<Collected>(result).Items.Count is 0);
        Assert.Equal(new[] { (1, 2) }, source.Requested.ToArray());
    }

    [Fact]
    public async Task An_empty_dataset_reported_as_one_empty_page_reads_only_page_oneAsync()
    {
        var source = new FakePageSource((page, size) => new PageLoaded(Sample.Page(1, 2, 1, 0)));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.True(Assert.IsType<Collected>(result).Items.Count is 0);
        Assert.True(source.Requested.Count is 1);
    }

    [Fact]
    public async Task A_complete_crawl_at_the_page_cap_is_acceptedAsync()
    {
        var source = Sample.Upstream(Sample.ValidRecords(200));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(Enumerable.Range(1, 200).ToArray(), Assert.IsType<Collected>(result).Items.Select(item => item.Id).ToArray());
        Assert.Equal(Enumerable.Range(1, 100).Select(page => (page, 2)).ToArray(), source.Requested.ToArray());
    }

    [Fact]
    public async Task Pending_request_clamp_boundaries_are_observedAsync()
    {
        foreach (var remaining in new[] { 0, 1, 7, 8, 9 })
        {
            var source = new PendingBoundaryPageSource(remaining);
            var collecting = new InventoryCollector(source, new CollectorSettings(1, 20)).CollectAsync(CancellationToken.None);
            Assert.Equal(1 + Math.Clamp(remaining, 1, 8), source.Requested.Count);
            source.FailPending();
            Assert.Equal(Problem.UpstreamUnreachable, Assert.IsType<CollectFailed>(await collecting.WaitAsync(TimeSpan.FromSeconds(5))).Problem);
        }
    }

    [Fact]
    public async Task Read_ahead_respects_the_upstream_concurrency_limitAsync()
    {
        var source = new PendingBoundaryPageSource(9);
        var collecting = new InventoryCollector(source, new CollectorSettings(1, 20, 2)).CollectAsync(CancellationToken.None);
        Assert.Equal(3, source.Requested.Count);
        source.FailPending();
        Assert.Equal(Problem.UpstreamUnreachable, Assert.IsType<CollectFailed>(await collecting.WaitAsync(TimeSpan.FromSeconds(5))).Problem);
    }

    [Fact]
    public async Task Ledger_capacity_clamp_accepts_totals_on_both_sidesAsync()
    {
        foreach (var count in new[] { 24999, 25000, 25001 })
        {
            var source = Sample.Upstream(Sample.ValidRecords(count));
            var result = await new InventoryCollector(source, new CollectorSettings(25, 1001)).CollectAsync(CancellationToken.None);
            Assert.Equal(count, Assert.IsType<Collected>(result).Items.Count);
            Assert.Equal((count + 24) / 25, source.Requested.Count);
        }
    }

    [Fact]
    public async Task More_pages_than_the_cap_are_refused_after_page_oneAsync()
    {
        var source = new FakePageSource((page, size) => new PageLoaded(Sample.Page(1, 2, 101, 202, Sample.Valid(1), Sample.Valid(2))));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.TooManyPages, 1, 0, 0), result);
        Assert.True(source.Requested.Count is 1);
    }

    [Fact]
    public async Task A_failed_first_page_stops_with_its_problem_and_statusAsync()
    {
        var source = new FakePageSource((page, size) => new CollectFailed(Problem.UpstreamStatus, page, 0, 503));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.UpstreamStatus, 1, 0, 503), result);
        Assert.True(source.Requested.Count is 1);
    }

    [Fact]
    public async Task A_page_failure_preserves_the_transport_kindAsync()
    {
        var source = new FakePageSource((page, size) => new CollectFailed(Problem.UpstreamUnreachable, page, 0, 0, "HttpRequestException"));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.UpstreamUnreachable, 1, 0, 0, "HttpRequestException"), result);
    }

    [Fact]
    public async Task An_inconsistent_first_page_fails_at_page_oneAsync()
    {
        var source = new FakePageSource((page, size) => new PageLoaded(Sample.Page(2, 2, 2, 3)));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.PageMismatch, 1, 0, 0), result);
    }

    [Fact]
    public async Task The_staging_shape_with_a_repeat_at_the_start_of_even_pages_is_collected_in_fullAsync()
    {
        var records = Sample.ValidRecords(5);
        var source = new FakePageSource((page, size) => new PageLoaded(page == 1 ? Sample.Page(1, 2, 3, 5, records[0], records[1]) : page == 2 ? Sample.Page(2, 2, 3, 5, records[1], records[2], records[3]) : Sample.Page(3, 2, 3, 5, records[4])));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, Assert.IsType<Collected>(result).Items.Select(item => item.Id).ToArray());
    }

    [Fact]
    public async Task A_bad_record_on_page_one_stops_the_read_before_page_twoAsync()
    {
        var upstream = Sample.Upstream(Sample.ValidRecords(4));
        var source = new FakePageSource((page, size) => page == 1 ? new PageLoaded(Sample.Page(1, 2, 2, 4, Sample.Valid(1), Sample.Valid(2) with { Name = " " })) : upstream.Answer(page, size));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.InvalidRecord, 1, 2, 0), result);
        Assert.True(source.Requested.Count is 1);
    }

    [Fact]
    public async Task A_failed_later_page_stops_at_that_pageAsync()
    {
        var upstream = Sample.Upstream(Sample.ValidRecords(5));
        var source = new FakePageSource((page, size) => page == 2 ? new CollectFailed(Problem.UpstreamUnreachable, 2, 0, 0) : upstream.Answer(page, size));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.UpstreamUnreachable, 2, 0, 0), result);
        Assert.Equal(new[] { (1, 2), (2, 2) }, source.Requested.ToArray());
    }

    [Fact]
    public async Task A_later_page_with_changed_totals_fails_at_its_numberAsync()
    {
        var upstream = Sample.Upstream(Sample.ValidRecords(5));
        var source = new FakePageSource((page, size) => page == 3 ? new PageLoaded(Sample.Page(3, 2, 3, 6, Sample.Valid(5))) : upstream.Answer(page, size));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.PageMismatch, 3, 0, 0), result);
    }

    [Fact]
    public async Task A_short_or_empty_middle_page_is_allowed_when_the_distinct_total_is_reachedAsync()
    {
        var records = Sample.ValidRecords(4);
        var source = new FakePageSource((page, size) => new PageLoaded(page == 1 ? Sample.Page(1, 2, 3, 4, records[0], records[1]) : page == 2 ? Sample.Page(2, 2, 3, 4) : Sample.Page(3, 2, 3, 4, records[2], records[3])));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(4, Assert.IsType<Collected>(result).Items.Count);
        Assert.Equal(new[] { 1, 2, 3, 4 }, Assert.IsType<Collected>(result).Items.Select(item => item.Id).ToArray());
    }

    [Fact]
    public async Task A_conflicting_copy_across_pages_is_reported_by_the_mergeAsync()
    {
        var records = Sample.ValidRecords(4);
        var source = new FakePageSource((page, size) => page == 2 ? new PageLoaded(Sample.Page(2, 2, 2, 4, records[1] with { Price = 9m }, records[2])) : Sample.Upstream(records).Answer(page, size));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.ConflictingRecord, 2, 2, 0), result);
    }

    [Fact]
    public async Task A_record_repeated_exactly_on_the_next_page_counts_onceAsync()
    {
        var records = Sample.ValidRecords(4);
        var source = new FakePageSource((page, size) => new PageLoaded(page == 1 ? Sample.Page(1, 2, 3, 4, records[0], records[1]) : page == 2 ? Sample.Page(2, 2, 3, 4, records[1], records[2]) : Sample.Page(3, 2, 3, 4, records[3])));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new[] { 1, 2, 3, 4 }, Assert.IsType<Collected>(result).Items.Select(item => item.Id).ToArray());
    }

    [Fact]
    public async Task The_callers_token_reaches_every_page_requestAsync()
    {
        var source = Sample.Upstream(Sample.ValidRecords(3));
        using var cancellation = new CancellationTokenSource();
        await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(cancellation.Token);
        Assert.Equal(2, source.Tokens.Count);
        Assert.True(source.Tokens.All(token => token == cancellation.Token));
    }

    [Fact]
    public async Task Cancellation_passes_through_the_collectorAsync()
    {
        var source = new FakePageSource((page, size) => throw new OperationCanceledException());
        await Assert.ThrowsAsync<OperationCanceledException>(() => new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None));
    }

    [Fact]
    public async Task A_later_page_with_the_wrong_number_fails_at_its_numberAsync()
    {
        var upstream = Sample.Upstream(Sample.ValidRecords(5));
        var source = new FakePageSource((page, size) => page == 2 ? new PageLoaded(Sample.Page(3, 2, 3, 5, Sample.Valid(3))) : upstream.Answer(page, size));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.PageMismatch, 2, 0, 0), result);
    }

    [Fact]
    public async Task A_later_page_bringing_too_many_new_records_is_refused_at_its_numberAsync()
    {
        var upstream = Sample.Upstream(Sample.ValidRecords(5));
        var source = new FakePageSource((page, size) => page == 2 ? new PageLoaded(Sample.Page(2, 2, 3, 5, Sample.Valid(3), Sample.Valid(4), Sample.Valid(5))) : upstream.Answer(page, size));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.PageMismatch, 2, 0, 0), result);
    }

    [Fact]
    public async Task A_repeat_that_makes_the_distinct_total_unreachable_stops_at_that_pageAsync()
    {
        var records = Sample.ValidRecords(4);
        var source = new FakePageSource((page, size) => new PageLoaded(page == 1 ? Sample.Page(1, 2, 3, 5, records[0], records[1]) : page == 2 ? Sample.Page(2, 2, 3, 5, records[0], records[1]) : Sample.Page(3, 2, 3, 5, records[3])));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.CountMismatch, 2, 0, 0), result);
        Assert.Equal(new[] { (1, 2), (2, 2) }, source.Requested.ToArray());
    }

    [Fact]
    public async Task A_short_distinct_total_after_every_page_fails_at_the_last_pageAsync()
    {
        var records = Sample.ValidRecords(4);
        var source = new FakePageSource((page, size) => new PageLoaded(page == 1 ? Sample.Page(1, 2, 3, 5, records[0], records[1]) : page == 2 ? Sample.Page(2, 2, 3, 5, records[2], records[3]) : Sample.Page(3, 2, 3, 5, records[3])));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.CountMismatch, 3, 0, 0), result);
        Assert.Equal(new[] { (1, 2), (2, 2), (3, 2) }, source.Requested.ToArray());
    }

    [Fact]
    public async Task Reaching_the_distinct_total_early_still_checks_remaining_pagesAsync()
    {
        var records = Sample.ValidRecords(3);
        var source = new FakePageSource((page, size) => new PageLoaded(page == 1 ? Sample.Page(1, 2, 3, 3, records[0], records[1]) : page == 2 ? Sample.Page(2, 2, 3, 3, records[2]) : Sample.Page(3, 2, 3, 3, records[2])));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(3, Assert.IsType<Collected>(result).Items.Count);
        Assert.Equal(new[] { (1, 2), (2, 2), (3, 2) }, source.Requested.ToArray());
    }

    [Fact]
    public async Task Exceeding_the_distinct_total_stops_at_that_pageAsync()
    {
        var records = Sample.ValidRecords(4);
        var source = new FakePageSource((page, size) => new PageLoaded(page == 1 ? Sample.Page(1, 2, 3, 3, records[0], records[1]) : Sample.Page(2, 2, 3, 3, records[2], records[3])));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new CollectFailed(Problem.CountMismatch, 2, 0, 0), result);
        Assert.Equal(new[] { (1, 2), (2, 2) }, source.Requested.ToArray());
    }

    [Fact]
    public async Task Valid_first_and_later_page_results_are_acceptedAsync()
    {
        var source = new FakePageSource((page, size) => new PageLoaded(page == 1 ? Sample.Page(1, 2, 2, 3, Sample.Valid(1), Sample.Valid(2)) : Sample.Page(2, 2, 2, 3, Sample.Valid(3))));
        var result = await new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None);
        Assert.Equal(new[] { 1, 2, 3 }, Assert.IsType<Collected>(result).Items.Select(item => item.Id).ToArray());
        Assert.Equal(new[] { (1, 2), (2, 2) }, source.Requested.ToArray());
    }

    [Fact]
    public async Task An_unknown_first_page_result_is_rejected_explicitlyAsync()
    {
        var source = new FakePageSource((page, size) => new UnknownPageResult());
        await Assert.ThrowsAsync<InvalidOperationException>(() => new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task An_unknown_later_page_result_is_rejected_explicitlyAsync()
    {
        var upstream = Sample.Upstream(Sample.ValidRecords(3));
        var source = new FakePageSource((page, size) => page == 2 ? new UnknownPageResult() : upstream.Answer(page, size));
        await Assert.ThrowsAsync<InvalidOperationException>(() => new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task A_missing_first_page_result_is_rejected_explicitlyAsync()
    {
        var source = new FakePageSource((page, size) => null!);
        await Assert.ThrowsAsync<InvalidOperationException>(() => new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None));
    }

    [Fact]
    public async Task A_missing_later_page_result_is_rejected_explicitlyAsync()
    {
        var upstream = Sample.Upstream(Sample.ValidRecords(3));
        var source = new FakePageSource((page, size) => page == 2 ? null! : upstream.Answer(page, size));
        await Assert.ThrowsAsync<InvalidOperationException>(() => new InventoryCollector(source, new CollectorSettings(2, 100)).CollectAsync(CancellationToken.None));
    }

    [Fact]
    public void New_InventoryCollector_null_new_CollectorSettings_2_100_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new InventoryCollector(null!, new CollectorSettings(2, 100)));
    }

    [Fact]
    public void New_InventoryCollector_Sample_Upstream_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new InventoryCollector(Sample.Upstream([]), null!));
    }
}
