using System;
using System.Net;
using Inventory.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace Inventory.Mock;

internal sealed class MockEndpoint
{
    public const string Route = "/api/records";

    private readonly MockOptions _options;
    private readonly IFaultPlan _faults;
    private readonly LazyMockRecords _records;

    public MockEndpoint(IOptions<MockOptions> options, IFaultPlan faults)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(faults);
        _options = options.Value;
        _faults = faults;
        ArgumentOutOfRangeException.ThrowIfGreaterThan(_options.RecordCount, 1000000);
        _records = new LazyMockRecords(_options.RecordCount);
    }

    public IResult Handle(HttpRequest request, int page, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!HasKey(request))
        {
            return TypedResults.Unauthorized();
        }

        return Answer(page, pageSize);
    }

    private bool HasKey(HttpRequest request) => string.Equals(request.Headers[_options.ApiKeyHeader].ToString(), _options.ApiKey, StringComparison.Ordinal);

    private IResult Answer(int page, int pageSize)
    {
        if (!IsInRange(page, pageSize))
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest, title: "page or pageSize outside the accepted range");
        }

        if (_faults.ShouldFail(page))
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Something went wrong on our side");
        }

        return TypedResults.Ok(MockCatalog.Page(_records, page, pageSize));
    }

    private static bool IsInRange(int page, int pageSize) => page >= 1 && pageSize is >= PageRules.MinPageSize and <= PageRules.MaxPageSize;
}
