using Inventory.Api;

namespace Inventory.Tests;

public sealed class InventoryReaderTests
{
    [Fact]
    public async Task A_complete_dataset_is_aggregated_and_mappedAsync()
    {
        var result = await Endpoints.Reader(new FixedCollector(new Collected([Sample.Item(1, "TOOLS", 2m, 3)]))).ReadAsync(CancellationToken.None);
        Assert.Null(result.Failure);
        Assert.Equal("$6.00", result.Snapshot!.Categories.Single().TotalInventoryValueDisplay);
    }

    [Fact]
    public async Task An_empty_dataset_is_aggregated_and_mappedAsync()
    {
        var result = await Endpoints.Reader(new FixedCollector(new Collected([]))).ReadAsync(CancellationToken.None);
        Assert.Null(result.Failure);
        Assert.True(result.Snapshot!.Categories.Count is 0);
        Assert.True(result.Snapshot!.ExcludedItems.Count is 0);
    }

    [Fact]
    public async Task A_collection_failure_is_passed_through_unchangedAsync()
    {
        var failure = new CollectFailed(Problem.BadBody, 3, 0, 200);
        var result = await Endpoints.Reader(new FixedCollector(failure)).ReadAsync(CancellationToken.None);
        Assert.Equal(new ReadResult(null, failure), result);
    }

    [Fact]
    public async Task A_total_too_large_to_represent_becomes_a_value_overflowAsync()
    {
        var result = await Endpoints.Reader(new FixedCollector(new Collected([Sample.Item(1, "TOOLS", decimal.MaxValue, 2)]))).ReadAsync(CancellationToken.None);
        Assert.Equal(new ReadResult(null, new CollectFailed(Problem.ValueOverflow, 0, 0, 0)), result);
    }

    [Fact]
    public async Task A_mapper_overflow_becomes_a_value_overflowAsync()
    {
        var reader = new InventoryReader(new FixedCollector(new Collected([])), new InventoryAggregator(), new OverflowingMapper());
        var result = await reader.ReadAsync(CancellationToken.None);
        Assert.Equal(new ReadResult(null, new CollectFailed(Problem.ValueOverflow, 0, 0, 0)), result);
    }

    [Fact]
    public async Task A_non_overflow_aggregator_exception_propagatesAsync()
    {
        var reader = Endpoints.Reader(new FixedCollector(new Collected([null!])));
        await Assert.ThrowsAsync<ArgumentNullException>(() => reader.ReadAsync(CancellationToken.None));
    }

    [Fact]
    public async Task A_maximum_representable_total_is_acceptedAsync()
    {
        var result = await Endpoints.Reader(new FixedCollector(new Collected([Sample.Item(1, "TOOLS", decimal.MaxValue, 1)]))).ReadAsync(CancellationToken.None);
        Assert.Null(result.Failure);
        Assert.Equal(decimal.MaxValue, result.Snapshot!.Categories.Single().TotalInventoryValue);
    }

    [Fact]
    public async Task Cancellation_during_the_last_page_is_observed_before_mappingAsync()
    {
        using var cancellation = new CancellationTokenSource();
        var source = new FakePageSource((page, size) => { cancellation.Cancel(); return new PageLoaded(Sample.Page(1, 2, 1, 1, Sample.Valid(1))); });
        var reader = Endpoints.Reader(new InventoryCollector(source, new CollectorSettings(2, 100)));
        await Assert.ThrowsAsync<OperationCanceledException>(() => reader.ReadAsync(cancellation.Token));
    }

    [Fact]
    public async Task The_last_page_maps_when_not_cancelledAsync()
    {
        var source = new FakePageSource((page, size) => new PageLoaded(Sample.Page(1, 2, 1, 1, Sample.Valid(1))));
        var reader = Endpoints.Reader(new InventoryCollector(source, new CollectorSettings(2, 100)));
        var result = await reader.ReadAsync(CancellationToken.None);
        Assert.Null(result.Failure);
        Assert.Equal("$10.00", result.Snapshot!.Categories.Single().TotalInventoryValueDisplay);
    }

    [Fact]
    public async Task A_missing_collection_result_is_rejected_explicitlyAsync()
    {
        var reader = Endpoints.Reader(new FixedCollector(null!));
        await Assert.ThrowsAsync<InvalidOperationException>(() => reader.ReadAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Valid_dependencies_and_a_non_null_result_pass_the_guardsAsync()
    {
        var reader = new InventoryReader(new FixedCollector(new Collected([])), new InventoryAggregator(), Endpoints.Mapper());
        var result = await reader.ReadAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Null(result.Failure);
        Assert.True(result.Snapshot is not null);
    }

    [Fact]
    public async Task An_unexpected_non_null_collection_result_passes_the_null_guardAsync()
    {
        var reader = new InventoryReader(new FixedCollector(new PageLoaded(Sample.Page(1, 17, 0, 0))), new InventoryAggregator(), Endpoints.Mapper());
        await Assert.ThrowsAsync<InvalidCastException>(() => reader.ReadAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void Constructor_accepts_non_null_dependencies()
    {
        Assert.True(new InventoryReader(new FixedCollector(new Collected([])), new InventoryAggregator(), Endpoints.Mapper()) is not null);
    }

    [Fact]
    public void New_InventoryReader_null_new_InventoryAggregator_Endpoints_Mapper_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new InventoryReader(null!, new InventoryAggregator(), Endpoints.Mapper()));
    }

    [Fact]
    public void New_InventoryReader_new_FixedCollector_new_Collected_null_Endpoints_Mapper_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new InventoryReader(new FixedCollector(new Collected([])), null!, Endpoints.Mapper()));
    }

    [Fact]
    public void New_InventoryReader_new_FixedCollector_new_Collected_new_InventoryAggregator_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new InventoryReader(new FixedCollector(new Collected([])), new InventoryAggregator(), null!));
    }
}
