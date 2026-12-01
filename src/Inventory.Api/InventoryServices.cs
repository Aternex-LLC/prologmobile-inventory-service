using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Inventory.Api;

internal static class InventoryServices
{
    public static IServiceCollection AddInventory(IServiceCollection services)
    {
        services.AddOptions<CollectorOptions>().BindConfiguration(CollectorOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<IOptions<CollectorOptions>>().Value;
            return new CollectorSettings(options.PageSize, options.MaxPages, provider.GetRequiredService<IOptions<UpstreamOptions>>().Value.ConcurrencyLimit);
        });
        UpstreamClientServices.AddUpstreamClient<IRecordPageSource, RecordsClient>(services);
        SnapshotServices.AddSnapshotSource<InventoryReader>(services);
        MoneyServices.AddMoney(services);
        services.AddTransient<IInventoryCollector, InventoryCollector>();
        services.AddSingleton<IInventoryAggregator, InventoryAggregator>();
        services.AddSingleton<IResponseMapper, ResponseMapper>();
        services.AddTransient<InventoryEndpoint>();
        return services;
    }
}
