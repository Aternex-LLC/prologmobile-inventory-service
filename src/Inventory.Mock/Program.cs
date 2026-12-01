using System.Diagnostics.CodeAnalysis;

namespace Inventory.Mock;

internal static class Program
{
    [ExcludeFromCodeCoverage(Justification = "Host entry point until the plan specifies this project")]
    public static async Task Main(string[] args)
    {
        await using var app = WebApplication.CreateBuilder(args).Build();
        await app.RunAsync();
    }
}
