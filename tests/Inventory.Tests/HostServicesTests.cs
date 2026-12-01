using Inventory.Api;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Inventory.Tests;

public sealed class HostServicesTests
{
    [Fact]
    public void HostServices_AddHostPolicies_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => HostServices.AddHostPolicies(null!));
    }
}
