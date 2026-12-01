using Inventory.Api;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;

namespace Inventory.Tests;

public sealed class UpstreamClientServicesTests
{
    [Fact]
    public void UpstreamClientServices_Configure_new_ServiceCollection_BuildServiceProvider_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => UpstreamClientServices.Configure(new ServiceCollection().BuildServiceProvider(), null!));
    }

    [Fact]
    public void UpstreamClientServices_Resilience_null_new_ServiceCollection_BuildServiceProvider_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => UpstreamClientServices.Resilience(null!, new ServiceCollection().BuildServiceProvider()));
    }
}
