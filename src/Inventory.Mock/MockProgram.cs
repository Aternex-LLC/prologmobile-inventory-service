using Inventory.Api;
using Microsoft.AspNetCore.Http;

namespace Inventory.Mock;

internal static class MockProgram
{
    public static WebApplication CreateMockApp(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddOptions<MockOptions>().BindConfiguration(MockOptions.SectionName).ValidateDataAnnotations().Validate(options => Inventory.Api.UpstreamOptionsRules.IsUsableHeader(new Inventory.Api.UpstreamOptions { ApiKey = options.ApiKey, ApiKeyHeader = options.ApiKeyHeader }), "Invalid ApiKey or ApiKeyHeader").ValidateOnStart();
        builder.Services.AddSingleton<IFaultPlan, FaultPlan>();
        builder.Services.AddSingleton<MockEndpoint>();
        var app = builder.Build();
        app.MapGet(MockEndpoint.Route, MockProgram.Records);
        return app;
    }

    public static IResult Records(MockEndpoint endpoint, HttpRequest request, int page = 1, int pageSize = 20)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        ArgumentNullException.ThrowIfNull(request);
        return endpoint.Handle(request, page, pageSize);
    }
}
