using System.Diagnostics.CodeAnalysis;
using System.Net;
using Inventory.Api;

namespace Inventory.Tests;

public sealed class ProgramHttpTests
{
    [Fact]
    public async Task The_health_route_answers_200_over_real_httpAsync()
    {
        await using var app = Program.CreateApp(["--urls=http://127.0.0.1:0"]);
        await app.StartAsync();
        using var client = new HttpClient();
        using var response = await client.GetAsync(new Uri(app.Urls.First() + Program.HealthRoute));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task An_unhandled_exception_is_answered_as_a_500_problemAsync()
    {
        await using var app = Program.CreateApp(["--urls=http://127.0.0.1:0"]);
        Microsoft.AspNetCore.Builder.EndpointRouteBuilderExtensions.MapGet(app, "/boom", (Func<string>)(() => throw new InvalidOperationException("boom")));
        await app.StartAsync();
        using var client = new HttpClient();
        using var response = await client.GetAsync(new Uri(app.Urls.First() + "/boom"));
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
    }
}
