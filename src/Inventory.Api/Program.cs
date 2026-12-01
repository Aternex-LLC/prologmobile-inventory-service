using System.Diagnostics.CodeAnalysis;

namespace Inventory.Api;

internal static class Program
{
    public const string HealthRoute = "/health";

    [ExcludeFromCodeCoverage(Justification = "Process entry point; CreateApp is tested over real HTTP")]
    public static async Task Main(string[] args)
    {
        await using var app = CreateApp(args);
        await app.RunAsync();
    }

    public static WebApplication CreateApp(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddProblemDetails();
        builder.Services.AddHealthChecks();
        var app = builder.Build();
        app.UseExceptionHandler();
        app.MapHealthChecks(HealthRoute);
        return app;
    }
}
