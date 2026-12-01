namespace Inventory.Api;

internal sealed class InventoryReader : ISnapshotReader
{
    private readonly IInventoryCollector _collector;
    private readonly IInventoryAggregator _aggregator;
    private readonly IResponseMapper _mapper;

    public InventoryReader(IInventoryCollector collector, IInventoryAggregator aggregator, IResponseMapper mapper)
    {
        ArgumentNullException.ThrowIfNull(collector);
        ArgumentNullException.ThrowIfNull(aggregator);
        ArgumentNullException.ThrowIfNull(mapper);
        _collector = collector;
        _aggregator = aggregator;
        _mapper = mapper;
    }

    public async Task<ReadResult> ReadAsync(CancellationToken cancellationToken)
    {
        var result = await _collector.CollectAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        if (result is null)
        {
            throw new InvalidOperationException("Unknown collection result.");
        }

        if (result is CollectFailed failed)
        {
            return new ReadResult(null, failed);
        }

        return Summarize((Collected)result);
    }

    private ReadResult Summarize(Collected collected)
    {
        try
        {
            var aggregate = _aggregator.Summarize(collected.Items);
            return new ReadResult(_mapper.Map(aggregate), null);
        }
        catch (OverflowException)
        {
            return new ReadResult(null, new CollectFailed(Problem.ValueOverflow, 0, 0, 0));
        }
    }
}
