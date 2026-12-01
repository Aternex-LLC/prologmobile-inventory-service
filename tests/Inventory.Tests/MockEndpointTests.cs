using System;
using System.Net;
using Inventory.Api;
using Inventory.Mock;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Inventory.Tests;

public sealed class MockEndpointTests
{
    [Fact]
    public void Small_and_large_catalogs_return_their_requested_pages()
    {
        var request = new DefaultHttpContext().Request;
        request.Headers["X-Api-Key"] = "k";
        foreach (var count in new[] { 25, 26 })
        {
            var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "k", RecordCount = count });
            var endpoint = new MockEndpoint(options, new FaultPlan(options));
            var page = ((Ok<RecordPage>)endpoint.Handle(request, 2, 24)).Value!;
            Assert.Equal(count, page.TotalRecords);
            Assert.True(page.Records!.Select(record => record!.Id).SequenceEqual(Enumerable.Range(1025, count - 24).Select(id => (int?)id)));
        }
    }

    [Fact]
    public void Handle_does_not_revalidate_bound_options()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "k", FailPages = "1,typo" });
        var faults = new FaultPlan(Microsoft.Extensions.Options.Options.Create(new MockOptions()));
        var endpoint = new MockEndpoint(options, faults);
        var request = new DefaultHttpContext().Request;
        request.Headers["X-Api-Key"] = "k";
        Assert.True(endpoint.Handle(request, 1, 20) is Microsoft.AspNetCore.Http.HttpResults.Ok<Inventory.Api.RecordPage>);
    }

    [Fact]
    public void Constructor_enforces_catalog_record_count_bounds()
    {
        var faults = new FaultPlan(Microsoft.Extensions.Options.Options.Create(new MockOptions()));
        var zero = Microsoft.Extensions.Options.Options.Create(new MockOptions { RecordCount = 0, ApiKey = "k" });
        var maximum = Microsoft.Extensions.Options.Options.Create(new MockOptions { RecordCount = 1000000 });
        var negative = Microsoft.Extensions.Options.Options.Create(new MockOptions { RecordCount = -1 });
        var aboveMaximum = Microsoft.Extensions.Options.Options.Create(new MockOptions { RecordCount = 1000001 });
        var emptyEndpoint = new MockEndpoint(zero, faults);
        var request = new DefaultHttpContext().Request;
        request.Headers["X-Api-Key"] = "k";
        var emptyPage = ((Ok<RecordPage>)emptyEndpoint.Handle(request, 1, 1)).Value!;
        Assert.Equal((0, 0, 0), (emptyPage.TotalRecords, emptyPage.TotalPages, emptyPage.Records!.Count));
        Assert.True(new MockEndpoint(maximum, faults) is not null);
        Assert.Throws<ArgumentOutOfRangeException>(() => new MockEndpoint(negative, faults));
        Assert.Throws<ArgumentOutOfRangeException>(() => new MockEndpoint(aboveMaximum, faults));
    }

    [Fact]
    public void Pagination_boundaries_are_checked_by_the_endpoint()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "mock-key" });
        var endpoint = new MockEndpoint(options, new FaultPlan(options));
        var request = new DefaultHttpContext().Request;
        request.Headers["X-Api-Key"] = "mock-key";
        Assert.Equal(200, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, 1, 1)).StatusCode);
        Assert.Equal(200, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, 1, 25)).StatusCode);
        Assert.Equal(400, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, 0, 20)).StatusCode);
        Assert.Equal("page or pageSize outside the accepted range", ((Microsoft.AspNetCore.Http.HttpResults.ProblemHttpResult)endpoint.Handle(request, 0, 20)).ProblemDetails.Title);
        Assert.Equal(400, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, -1, 20)).StatusCode);
        Assert.Equal(400, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, 1, 0)).StatusCode);
        Assert.Equal(400, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, 1, 26)).StatusCode);
    }

    [Fact]
    public void Authentication_and_range_checks_precede_fail_once_faults()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "mock-key", FailOncePages = "1" });
        var endpoint = new MockEndpoint(options, new FaultPlan(options));
        var request = new DefaultHttpContext().Request;
        Assert.Equal(401, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, 1, 26)).StatusCode);
        Assert.Equal(401, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, 1, 1)).StatusCode);
        request.Headers["X-Api-Key"] = "mock-key";
        Assert.Equal(400, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, 1, 26)).StatusCode);
        Assert.Equal(500, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, 1, 1)).StatusCode);
        Assert.Equal(200, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, 1, 1)).StatusCode);
    }

    [Fact]
    public void Injected_failure_has_the_expected_problem_title()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "mock-key", FailPages = "2" });
        var endpoint = new MockEndpoint(options, new FaultPlan(options));
        var request = new DefaultHttpContext().Request;
        request.Headers["X-Api-Key"] = "mock-key";
        var result = (Microsoft.AspNetCore.Http.HttpResults.ProblemHttpResult)endpoint.Handle(request, 2, 1);
        Assert.Equal(500, result.StatusCode);
        Assert.Equal("Something went wrong on our side", result.ProblemDetails.Title);
    }

    [Fact]
    public void Persistent_and_once_faults_have_distinct_lifetimes()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "mock-key", FailPages = "2", FailOncePages = "1" });
        var endpoint = new MockEndpoint(options, new FaultPlan(options));
        var request = new DefaultHttpContext().Request;
        request.Headers["X-Api-Key"] = "mock-key";
        Assert.Equal(500, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, 2, 1)).StatusCode);
        Assert.Equal(500, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, 2, 1)).StatusCode);
        Assert.Equal(500, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, 1, 1)).StatusCode);
        Assert.Equal(200, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, 1, 1)).StatusCode);
    }

    [Fact]
    public void Missing_and_empty_key_headers_are_distinct_and_rejected()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "mock-key", ApiKeyHeader = "X-Other-Key" });
        var endpoint = new MockEndpoint(options, new FaultPlan(options));
        var missing = new DefaultHttpContext().Request;
        var empty = new DefaultHttpContext().Request;
        empty.Headers["X-Other-Key"] = "";
        Assert.False(missing.Headers.ContainsKey("X-Other-Key"));
        Assert.True(empty.Headers.ContainsKey("X-Other-Key"));
        Assert.Equal("", empty.Headers["X-Other-Key"].ToString());
        Assert.Equal(401, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(missing, 1, 1)).StatusCode);
        Assert.Equal(401, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(empty, 1, 1)).StatusCode);
    }

    [Fact]
    public void The_configured_header_and_key_control_authentication()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "mock-key", ApiKeyHeader = "X-Other-Key" });
        var endpoint = new MockEndpoint(options, new FaultPlan(options));
        var configured = new DefaultHttpContext().Request;
        var defaultHeader = new DefaultHttpContext().Request;
        var wrong = new DefaultHttpContext().Request;
        configured.Headers["X-Other-Key"] = "mock-key";
        defaultHeader.Headers["X-Api-Key"] = "mock-key";
        wrong.Headers["X-Other-Key"] = "wrong";
        Assert.Equal(200, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(configured, 1, 1)).StatusCode);
        Assert.Equal(401, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(defaultHeader, 1, 1)).StatusCode);
        Assert.Equal(401, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(wrong, 1, 1)).StatusCode);
    }

    [Fact]
    public void Two_requests_return_equal_page_contents()
    {
        var endpoint = new MockEndpoint(Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "mock-key", RecordCount = 7 }), new FaultPlan(Microsoft.Extensions.Options.Options.Create(new MockOptions())));
        var request = new DefaultHttpContext().Request;
        request.Headers["X-Api-Key"] = "mock-key";
        var first = ((Ok<RecordPage>)endpoint.Handle(request, 1, 20)).Value!;
        var second = ((Ok<RecordPage>)endpoint.Handle(request, 1, 20)).Value!;
        Assert.Equal(7, first.Records!.Count);
        Assert.Equal(first.Records, second.Records);
        Assert.Equal(second.Page, first.Page);
        Assert.Equal(second.PageSize, first.PageSize);
        Assert.Equal(second.TotalPages, first.TotalPages);
        Assert.Equal(second.TotalRecords, first.TotalRecords);
    }

    [Fact]
    public void Inventory_Mock_MockProgram_Records_null_new_DefaultHttpContext_Request_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Inventory.Mock.MockProgram.Records(null!, new DefaultHttpContext().Request));
    }

    [Fact]
    public void Records_rejects_a_null_request_before_delegating()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "mock-key" });
        var endpoint = new MockEndpoint(options, new FaultPlan(options));
        var error = Assert.Throws<ArgumentNullException>(() => Inventory.Mock.MockProgram.Records(endpoint, null!));
        Assert.Equal("request", error.ParamName);
        Assert.False(error.StackTrace!.Contains("MockEndpoint.Handle", StringComparison.Ordinal));
    }

    [Fact]
    public void Null_arguments_are_rejected_and_non_null_arguments_are_accepted()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "k" });
        var faults = new FaultPlan(options);
        Assert.Throws<ArgumentNullException>(() => new MockEndpoint(null!, faults));
        Assert.True(new MockEndpoint(options, faults) is not null);
        Assert.Throws<ArgumentNullException>(() => new MockEndpoint(options, null!));
        var endpoint = new MockEndpoint(options, faults);
        Assert.Throws<ArgumentNullException>(() => endpoint.Handle(null!, 1, 1));
        var request = new DefaultHttpContext().Request;
        request.Headers["X-Api-Key"] = "k";
        Assert.Equal(200, ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)endpoint.Handle(request, 1, 1)).StatusCode);
    }

    [Fact]
    public void Options_RecordCount_limits_hold_on_both_sides()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MockEndpoint(Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "k", RecordCount = (1000000) + 1 }), new FaultPlan(Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "k" }))));
        Assert.True(Record.Exception(() => new MockEndpoint(Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "k", RecordCount = 1000000 }), new FaultPlan(Microsoft.Extensions.Options.Options.Create(new MockOptions { ApiKey = "k" })))) is null);
    }
}
