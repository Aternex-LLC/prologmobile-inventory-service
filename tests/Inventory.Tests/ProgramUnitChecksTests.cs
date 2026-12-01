using System.Text.Json;
using Inventory.Api;
using Inventory.Tests;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Inventory.Tests;

public sealed class ProgramUnitChecksTests
{
    [Fact]
    public async Task HttpClient_logging_is_filtered_below_warningAsync()
    {
        await using var app = Inventory.Api.Program.CreateApp([]);
        var logger = app.Services.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>().CreateLogger("System.Net.Http.HttpClient.Example");
        Assert.False(logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Information));
        Assert.True(logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning));
        var other = app.Services.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>().CreateLogger("Inventory.Api.Other");
        Assert.True(other.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Information));
    }

    [Fact]
    public async Task HandleAsync_refuses_a_missing_endpointAsync()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => Inventory.Api.Program.HandleAsync(null!, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task HandleAsync_accepts_a_valid_endpointAsync()
    {
        using var gate = new RefreshGate();
        var endpoint = Endpoints.Create(new FixedCollector(new CollectFailed(Problem.ConflictingRecord, 2, 17, 0)), gate);
        var result = await Inventory.Api.Program.HandleAsync(endpoint, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(result is ProblemHttpResult);
        Assert.Equal(502, ((ProblemHttpResult)result).StatusCode);
        Assert.Equal((object?)"ConflictingRecord", ((ProblemHttpResult)result).ProblemDetails.Extensions["problem"]);
        var details = ((ProblemHttpResult)result).ProblemDetails;
        Assert.True(details.Extensions.Keys.ToArray().SequenceEqual(new[] { "problem" }));
        Assert.Null(details.Detail);
        Assert.Null(details.Instance);
        var body = System.Text.Json.JsonSerializer.SerializeToElement(details);
        Assert.False(body.EnumerateObject().Select(property => property.Name).Except(new[] { "type", "title", "status", "traceId", "problem" }).Any());
    }

    [Fact]
    public void CustomizeProblemDetails_throws_for_null_context()
    {
        Assert.Throws<ArgumentNullException>(() => Inventory.Api.Program.CustomizeProblemDetails(null!));
    }

    [Fact]
    public void CustomizeProblemDetails_accepts_a_valid_context()
    {
        var http = new DefaultHttpContext();
        http.Features.Set<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>(new Microsoft.AspNetCore.Diagnostics.ExceptionHandlerFeature { Error = new InvalidOperationException() });
        var context = new Microsoft.AspNetCore.Http.ProblemDetailsContext { HttpContext = http, ProblemDetails = new Microsoft.AspNetCore.Mvc.ProblemDetails() };
        Inventory.Api.Program.CustomizeProblemDetails(context);
        Assert.Equal((object?)nameof(Problem.UnexpectedError), context.ProblemDetails.Extensions["problem"]);
    }
}
