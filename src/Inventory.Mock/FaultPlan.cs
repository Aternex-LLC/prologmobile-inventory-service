using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Linq;
using Microsoft.Extensions.Options;

namespace Inventory.Mock;

internal sealed class FaultPlan : IFaultPlan
{
    private readonly MockOptions _options;
    private readonly ConcurrentDictionary<int, byte> _failed = new();
    private readonly FrozenSet<int> _alwaysPages;
    private readonly FrozenSet<int> _oncePages;

    public FaultPlan(IOptions<MockOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value;
        _alwaysPages = ParsePages(_options.FailPages);
        _oncePages = ParsePages(_options.FailOncePages);
    }

    internal static FrozenSet<int> ParsePages(string pages) => MockOptions.SplitFaultPages(pages, StringSplitOptions.RemoveEmptyEntries).Select(MockOptions.ParseFaultPage).ToFrozenSet();

    public bool ShouldFail(int page)
    {
        var alwaysFails = _alwaysPages.Contains(page);
        var onceFails = _oncePages.Contains(page) && _failed.TryAdd(page, default);
        return alwaysFails || onceFails;
    }
}
