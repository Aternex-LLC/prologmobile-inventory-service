using Inventory.Tests;

namespace Inventory.Tests;

public sealed class ClientsTests
{
    [Fact]
    public void Clients_Header_is_X_Client_Key()
    {
        Assert.Equal("X-Client-Key", Clients.Header);
    }
}
