using Inventory.Api;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Inventory.Tests;

public sealed class InventoryServicesTests
{
    [Fact]
    public void InventoryServices_AddInventory_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => InventoryServices.AddInventory(null!));
    }

    [Fact]
    public void Registration_returns_the_supplied_service_collection()
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        Assert.True(ReferenceEquals(services, InventoryServices.AddInventory(services)));
    }

    [Fact]
    public async Task Configured_upstream_concurrency_reaches_collector_settingsAsync()
    {
        await using var app = Inventory.Api.Program.CreateApp(["--Upstream:BaseUrl=http://127.0.0.1:1/", "--Upstream:ApiKey=test-key", "--Upstream:ConcurrencyLimit=2"]);
        Assert.Equal(2, app.Services.GetRequiredService<CollectorSettings>().ConcurrencyLimit);
    }

    [Fact]
    public void Inventory_services_register_the_expected_types_and_lifetimes()
    {
        var services = InventoryServices.AddInventory(new Microsoft.Extensions.DependencyInjection.ServiceCollection());
        var collector = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IInventoryCollector));
        var aggregator = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IInventoryAggregator));
        var mapper = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IResponseMapper));
        var formatter = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IMoneyFormatter));
        var endpoint = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(InventoryEndpoint));
        Assert.Equal(typeof(InventoryCollector), collector.ImplementationType);
        Assert.Equal(Microsoft.Extensions.DependencyInjection.ServiceLifetime.Transient, collector.Lifetime);
        Assert.Equal(typeof(InventoryAggregator), aggregator.ImplementationType);
        Assert.Equal(Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton, aggregator.Lifetime);
        Assert.Equal(typeof(ResponseMapper), mapper.ImplementationType);
        Assert.Equal(Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton, mapper.Lifetime);
        Assert.Equal(typeof(UsdFormatter), formatter.ImplementationType);
        Assert.Equal(Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton, formatter.Lifetime);
        Assert.Equal(typeof(InventoryEndpoint), endpoint.ImplementationType);
        Assert.Equal(Microsoft.Extensions.DependencyInjection.ServiceLifetime.Transient, endpoint.Lifetime);
    }
}
