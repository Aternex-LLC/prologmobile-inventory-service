using Microsoft.Extensions.Options;

namespace Inventory.Api;

internal sealed class BudgetStartHandler : DelegatingHandler
{
    public static readonly HttpRequestOptionsKey<long> StartKey = new(nameof(BudgetStartHandler));
    private readonly TimeProvider _timeProvider;

    public BudgetStartHandler(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Options.Set(StartKey, _timeProvider.GetTimestamp());
        return base.SendAsync(request, cancellationToken);
    }
}
