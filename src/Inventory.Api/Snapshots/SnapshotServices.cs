using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Inventory.Api;

internal static class SnapshotServices
{
    public static IServiceCollection AddSnapshotSource<TReader>(IServiceCollection services)
        where TReader : class, ISnapshotReader
    {
        services.AddOptions<SnapshotOptions>().BindConfiguration(SnapshotOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ISnapshotCache, SnapshotCache>();
        services.AddSingleton<IRefreshGate, RefreshGate>();
        services.AddSingleton<ISnapshotDeadline, SnapshotDeadline>();
        services.AddTransient<ISnapshotReader, TReader>();
        services.AddTransient<ISnapshotSource, SnapshotSource>();
        return services;
    }
}
