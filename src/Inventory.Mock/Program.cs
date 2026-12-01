using System.Diagnostics.CodeAnalysis;
using Inventory.Api;

namespace Inventory.Mock;

internal static class MockEntryPoint
{
    [ExcludeFromCodeCoverage(Justification = "Process entry point; the mock host is tested with a real server")]
    public static async Task Main(string[] args)
    {
        await using var app = MockProgram.CreateMockApp(args);
        await app.RunAsync();
    }
}
