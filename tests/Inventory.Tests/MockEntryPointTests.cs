using System.Diagnostics.CodeAnalysis;
using Inventory.Mock;

namespace Inventory.Tests;

public sealed class MockEntryPointTests
{
    [Fact]
    public async Task Await_Inventory_Mock_MockEntryPoint_Main_null_throws_ArgumentNullExceptionAsync()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => Inventory.Mock.MockEntryPoint.Main(null!));
    }
}
