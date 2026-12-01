using Inventory.Mock;
using Inventory.Tests;

namespace Inventory.Tests;

public sealed class MockRequestAddressTests
{
    [Fact]
    public void Request_address_preserves_the_route_and_query()
    {
        var empty = MockRequestAddress.Build("http://127.0.0.1:1234", "");
        var bare = MockRequestAddress.Build("http://127.0.0.1:1234", "?");
        var query = MockRequestAddress.Build("http://127.0.0.1:1234", "?page=2&pageSize=5");
        Assert.Equal(Inventory.Mock.MockEndpoint.Route, empty.AbsolutePath);
        Assert.Equal("", empty.Query);
        Assert.Equal(Inventory.Mock.MockEndpoint.Route, bare.AbsolutePath);
        Assert.True(bare.Query is "" or "?");
        Assert.Equal(Inventory.Mock.MockEndpoint.Route, query.AbsolutePath);
        Assert.Equal("?page=2&pageSize=5", query.Query);
    }

    [Fact]
    public void MockRequestAddress_Build_http_127_0_0_1_1234_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => MockRequestAddress.Build("http://127.0.0.1:1234", null!));
    }

    [Fact]
    public void MockRequestAddress_Build_http_127_0_0_1_1234_page_2_throws_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => MockRequestAddress.Build("http://127.0.0.1:1234", "page=2"));
    }

    [Fact]
    public void MockRequestAddress_Build_http_127_0_0_1_1234_other_example_path_throws_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => MockRequestAddress.Build("http://127.0.0.1:1234", "//other.example/path"));
    }

    [Fact]
    public void MockRequestAddress_Build_http_127_0_0_1_1234_fragment_throws_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => MockRequestAddress.Build("http://127.0.0.1:1234", "#fragment"));
    }

    [Fact]
    public void MockRequestAddress_Build_http_127_0_0_1_1234_page_2_fragment_throws_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => MockRequestAddress.Build("http://127.0.0.1:1234", "?page=2#fragment"));
    }
}
