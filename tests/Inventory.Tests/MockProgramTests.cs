using Inventory.Api;
using Inventory.Mock;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace Inventory.Tests;

public sealed class MockProgramTests
{
    [Fact]
    public void Inventory_Mock_MockProgram_CreateMockApp_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Inventory.Mock.MockProgram.CreateMockApp(null!));
    }

    [Fact]
    public void Inventory_Mock_MockProgram_Records_null_new_DefaultHttpContext_Request_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Inventory.Mock.MockProgram.Records(null!, new DefaultHttpContext().Request));
    }

    [Fact]
    public void Inventory_Mock_MockProgram_Records_new_MockEndpoint_Microsoft_Extensions_Options_Options_Create_new_MockOptions_new_FaultPlan_Microsoft_Extensions_Options_Options_Create_new_MockOptions_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Inventory.Mock.MockProgram.Records(new MockEndpoint(Microsoft.Extensions.Options.Options.Create(new MockOptions()), new FaultPlan(Microsoft.Extensions.Options.Options.Create(new MockOptions()))), null!));
    }

    [Fact]
    public void Records_accepts_a_non_null_endpoint_and_request()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "k", RecordCount = 0 });
        var endpoint = new MockEndpoint(options, new FaultPlan(options));
        var request = new DefaultHttpContext().Request;
        request.Headers["X-Api-Key"] = "k";
        var result = (Microsoft.AspNetCore.Http.HttpResults.Ok<Inventory.Api.RecordPage>)Inventory.Mock.MockProgram.Records(endpoint, request);
        Assert.Equal(0, result.Value!.TotalRecords);
    }

    [Fact]
    public async Task CreateMockApp_binds_the_mock_configuration_sectionAsync()
    {
        await using var app = Inventory.Mock.MockProgram.CreateMockApp(["--Mock:ApiKey=section-key", "--Mock:RecordCount=42"]);
        var options = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<Microsoft.Extensions.Options.IOptions<MockOptions>>(app.Services).Value;
        Assert.Equal("section-key", options.ApiKey);
        Assert.Equal(42, options.RecordCount);
    }

    [Fact]
    public async Task Configured_header_rules_reject_invalid_optionsAsync()
    {
        foreach (var setting in new[] { "--Mock:ApiKey=", "--Mock:ApiKey=café", "--Mock:ApiKeyHeader=" })
        {
            await using var app = Inventory.Mock.MockProgram.CreateMockApp(["--Mock:ApiKey=k", setting]);
            var error = Record.Exception(() => Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<Microsoft.Extensions.Options.IOptions<MockOptions>>(app.Services).Value);
            Assert.True(error is Microsoft.Extensions.Options.OptionsValidationException rejected && rejected.Failures.Contains("Invalid ApiKey or ApiKeyHeader"));
        }
    }

    [Fact]
    public void Records_always_fails_a_configured_page()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "k", FailPages = "2" });
        var endpoint = new MockEndpoint(options, new FaultPlan(options));
        var request = new DefaultHttpContext().Request;
        request.Headers["X-Api-Key"] = "k";
        Assert.Equal(500, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 2, 20)).StatusCode);
        Assert.Equal(500, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 2, 20)).StatusCode);
    }

    [Fact]
    public void Records_rejects_unauthenticated_and_out_of_range_requests()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "k", RecordCount = 0 });
        var endpoint = new MockEndpoint(options, new FaultPlan(options));
        var request = new DefaultHttpContext().Request;
        Assert.Equal(401, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 1, 20)).StatusCode);
        request.Headers["X-Api-Key"] = "k";
        Assert.Equal(400, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 0, 20)).StatusCode);
        Assert.Equal(400, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 1, 0)).StatusCode);
        Assert.Equal(400, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 1, 26)).StatusCode);
        Assert.Equal(200, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 1, 20)).StatusCode);
    }

    [Fact]
    public void Records_authenticates_and_validates_before_consuming_a_fault()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "k", FailOncePages = "1" });
        var endpoint = new MockEndpoint(options, new FaultPlan(options));
        var request = new DefaultHttpContext().Request;
        Assert.Equal(401, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 1, 26)).StatusCode);
        request.Headers["X-Api-Key"] = "k";
        Assert.Equal(400, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 1, 26)).StatusCode);
        Assert.Equal(500, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 1, 20)).StatusCode);
        Assert.Equal(200, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 1, 20)).StatusCode);
    }

    [Fact]
    public void Records_accepts_non_null_arguments_at_the_guard_boundaries()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "k", RecordCount = 0 });
        var endpoint = new MockEndpoint(options, new FaultPlan(options));
        var request = new DefaultHttpContext().Request;
        request.Headers["X-Api-Key"] = "k";
        Assert.Null(Record.Exception(() => Inventory.Mock.MockProgram.Records(endpoint, request)));
        var page = ((Microsoft.AspNetCore.Http.HttpResults.Ok<Inventory.Api.RecordPage>)Inventory.Mock.MockProgram.Records(endpoint, request)).Value!;
        Assert.Equal((0, 1, 20), (page.TotalRecords, page.Page, page.PageSize));
    }

    [Fact]
    public void Records_enforces_pagination_boundaries_and_defaults()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "k", RecordCount = 0 });
        var endpoint = new MockEndpoint(options, new FaultPlan(options));
        var request = new DefaultHttpContext().Request;
        request.Headers["X-Api-Key"] = "k";
        var defaults = ((Microsoft.AspNetCore.Http.HttpResults.Ok<Inventory.Api.RecordPage>)Inventory.Mock.MockProgram.Records(endpoint, request)).Value!;
        Assert.Equal((1, 20), (defaults.Page, defaults.PageSize));
        Assert.Equal(200, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 1, 1)).StatusCode);
        Assert.Equal(200, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 1, 25)).StatusCode);
        Assert.Equal(200, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, int.MaxValue, 25)).StatusCode);
        Assert.Equal(400, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 0, 20)).StatusCode);
        Assert.Equal(200, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 1, 20)).StatusCode);
        Assert.Equal(400, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 1, 0)).StatusCode);
        Assert.Equal(400, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)Inventory.Mock.MockProgram.Records(endpoint, request, 1, 26)).StatusCode);
    }
}
