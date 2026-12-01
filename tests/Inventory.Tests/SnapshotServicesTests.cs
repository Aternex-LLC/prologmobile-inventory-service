using Inventory.Api;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Inventory.Tests;

public sealed class SnapshotServicesTests
{
    [Fact]
    public void The_snapshot_source_is_registered_with_its_parts()
    {
        var services = SnapshotServices.AddSnapshotSource<ScriptedReader>(new ServiceCollection().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build()).AddSingleton(new ReadResult(null, null)));
        using var provider = services.BuildServiceProvider();
        Assert.True(provider.GetRequiredService<ISnapshotSource>() is SnapshotSource);
    }

    [Fact]
    public void Snapshot_options_out_of_range_stop_the_start()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Snapshot:CacheSeconds"] = "-1" }).Build();
        var services = SnapshotServices.AddSnapshotSource<ScriptedReader>(new ServiceCollection().AddSingleton<IConfiguration>(configuration));
        using var provider = services.BuildServiceProvider();
        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IStartupValidator>().Validate());
    }
}
