using Inventory.Api;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Inventory.Tests;

public sealed class HostServicesHttpTests
{
    [Fact]
    public void Building_the_host_validates_every_registration()
    {
        var builder = WebApplication.CreateBuilder();
        HostServices.AddHostPolicies(builder);
        builder.Services.AddSingleton<Uri>();
        Assert.Throws<AggregateException>(() => builder.Build());
    }
}
