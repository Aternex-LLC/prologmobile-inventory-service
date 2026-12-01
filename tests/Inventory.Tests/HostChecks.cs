using System.ComponentModel.DataAnnotations;
using System.Net;
using Inventory.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Inventory.Tests;

internal static class HostChecks
{
    public static HttpContext Context(string address)
    {
        var context = new DefaultHttpContext { RequestServices = new ServiceCollection().AddSingleton(Microsoft.Extensions.Options.Options.Create(new RateOptions { RequestsPerMinute = 1 })).BuildServiceProvider() };
        context.Connection.RemoteIpAddress = IPAddress.Parse(address);
        return context;
    }

    public static bool IsValid(RateOptions options) => Validator.TryValidateObject(options, new ValidationContext(options), null, true);

    public static WebApplication Create(params string[] settings)
    {
        var builder = WebApplication.CreateBuilder(["--urls=http://127.0.0.1:0", .. settings]);
        HostServices.AddHostPolicies(builder);
        var app = builder.Build();
        app.UseRateLimiter();
        app.MapGet("/health", () => TypedResults.Text("Healthy"));
        app.MapGet("/limited", () => TypedResults.Text("Healthy")).RequireRateLimiting(HostPolicies.RatePolicy);
        return app;
    }

    public static async Task<HttpResponseMessage> GetAsync(WebApplication app, string path)
    {
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()), Timeout = TimeSpan.FromSeconds(10) };
        return await client.GetAsync(new Uri(path, UriKind.Relative));
    }
}
