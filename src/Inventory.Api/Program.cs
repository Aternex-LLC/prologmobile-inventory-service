using System.Diagnostics.CodeAnalysis;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Inventory.Api;

internal static class Program
{
    public const string HealthRoute = "/health";

    [ExcludeFromCodeCoverage(Justification = "Process entry point; CreateApp is tested with real servers")]
    public static async Task Main(string[] args)
    {
        await using var app = CreateApp(args);
        await app.RunAsync();
    }

    public static WebApplication CreateApp(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var builder = WebApplication.CreateBuilder(args);
        HostServices.AddHostPolicies(builder);
        builder.Logging.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);
        InventoryServices.AddInventory(builder.Services);
        builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = CustomizeProblemDetails);
        builder.Services.AddHealthChecks();
        var app = builder.Build();
        app.UseExceptionHandler();
        app.UseRateLimiter();
        app.MapGet(InventoryEndpoint.Route, HandleAsync).RequireRateLimiting(HostPolicies.RatePolicy);
        app.MapHealthChecks(HealthRoute);
        return app;
    }

    internal static void CustomizeProblemDetails(Microsoft.AspNetCore.Http.ProblemDetailsContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.HttpContext.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>() is not null)
        {
            context.ProblemDetails.Extensions["problem"] = nameof(Problem.UnexpectedError);
        }
    }

    public static Task<IResult> HandleAsync(InventoryEndpoint endpoint, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        return endpoint.HandleAsync(cancellationToken);
    }
}
