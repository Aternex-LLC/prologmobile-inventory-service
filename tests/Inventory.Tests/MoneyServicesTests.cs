using Inventory.Api;
using Microsoft.Extensions.Options;

namespace Inventory.Tests;

public sealed class MoneyServicesTests
{
    [Fact]
    public void Money_services_are_registered()
    {
        var services = MoneyServices.AddMoney(new ServiceCollection());
        using var provider = services.BuildServiceProvider();
        Assert.True(provider.GetRequiredService<IMoneyFormatter>() is UsdFormatter);
        var converter = Assert.Single(provider.GetRequiredService<IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>().Value.SerializerOptions.Converters);
        Assert.True(converter is MoneyJsonConverter);
    }

    [Fact]
    public void MoneyServices_AddMoney_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => MoneyServices.AddMoney(null!));
    }
}
