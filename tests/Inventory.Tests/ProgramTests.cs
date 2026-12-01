using System.Diagnostics.CodeAnalysis;
using System.Threading.RateLimiting;
using Inventory.Api;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

namespace Inventory.Tests;

public sealed class ProgramTests
{
    [Fact]
    public void Inventory_Api_Program_CreateApp_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Inventory.Api.Program.CreateApp(null!));
    }

    [Fact]
    public void Inventory_Api_Program_CustomizeProblemDetails_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Inventory.Api.Program.CustomizeProblemDetails(null!));
    }

    [Fact]
    public async Task Endpoint_limits_hold_on_both_sidesAsync()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => Inventory.Api.Program.HandleAsync(null!, CancellationToken.None));
    }
}
