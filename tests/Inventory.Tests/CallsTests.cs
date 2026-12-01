using System.Net;
using Inventory.Api;
using Inventory.Tests;

namespace Inventory.Tests;

public sealed class CallsTests
{
    [Fact]
    public void Mock_get_request_uses_the_address_and_optional_key_header()
    {
        using var withKey = new HttpRequestMessage();
        using var withoutKey = new HttpRequestMessage();
        Calls.ConfigureRequest(withKey, "http://127.0.0.1:1234", "?page=2&pageSize=5", "key", "X-Client-Key");
        Calls.ConfigureRequest(withoutKey, "http://127.0.0.1:1234", "", null, "X-Client-Key");
        Assert.Equal(MockRequestAddress.Build("http://127.0.0.1:1234", "?page=2&pageSize=5"), withKey.RequestUri);
        Assert.Equal(HttpMethod.Get, withKey.Method);
        Assert.Equal(MockRequestAddress.Build("http://127.0.0.1:1234", ""), withoutKey.RequestUri);
        Assert.Equal("key", withKey.Headers.GetValues("X-Client-Key").Single());
        Assert.False(withoutKey.Headers.Contains("X-Client-Key"));
        Assert.Throws<ArgumentException>(() => Calls.ConfigureRequest(withoutKey, "http://127.0.0.1:1234", "", "key", "Bad Header"));
    }
}
