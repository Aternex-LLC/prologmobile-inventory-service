using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging;

namespace Inventory.Api;

internal sealed partial class InventoryEndpoint
{
    public const string Route = "/inventory/categories";

    private readonly ILogger<InventoryEndpoint> _logger;
    private readonly ISnapshotSource _source;

    public InventoryEndpoint(ILogger<InventoryEndpoint> logger, ISnapshotSource source)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(source);
        _logger = logger;
        _source = source;
    }

    public async Task<IResult> HandleAsync(CancellationToken cancellationToken) => Answer(await _source.GetAsync(cancellationToken));

    private IResult Answer(ReadResult result)
    {
        if (result is { Snapshot: not null })
        {
            return TypedResults.Ok(result.Snapshot);
        }

        if (result is { Failure: not null })
        {
            return Fail(result.Failure);
        }

        return Fail(new CollectFailed(Problem.UnexpectedError, 0, 0, 0));
    }

    private IResult Fail(CollectFailed failed)
    {
        var hasContext = ProblemResponses.HasContext(failed.Problem);
        var fields = new KeyValuePair<string, object?>[] { new("Problem", failed.Problem), new("Page", ContextValue(hasContext, failed.Page)), new("RecordId", ContextValue(hasContext, failed.RecordId)), new("UpstreamStatus", ContextValue(hasContext, failed.Status)), new("Transport", failed.Transport) };
        _logger.Log(LogLevel.Warning, new EventId(), fields, null, (state, error) => "The inventory could not be collected: " + ProblemDiagnostics.Describe(failed) + (string.IsNullOrEmpty(failed.Transport) ? "" : $", transport {failed.Transport}"));
        return ProblemResponses.Render(failed.Problem);
    }

    private static int? ContextValue(bool hasContext, int value)
    {
        if (!hasContext)
        {
            return null;
        }

        return value > 0 ? value : null;
    }
}
