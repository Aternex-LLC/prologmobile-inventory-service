using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Inventory.Api;

internal static class HostPolicies
{
    public const string RatePolicy = "inventory";

    public static void ValidateServices(ServiceProviderOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.ValidateOnBuild = true;
        options.ValidateScopes = true;
    }

    public static void Server(Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.AddServerHeader = false;
    }

    public static void Limits(RateLimiterOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = RejectAsync;
        options.AddPolicy(RatePolicy, context => Partition(context));
    }

    public static ValueTask RejectAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.HttpContext.Response.Headers.RetryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter) ? Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture) : null;
        return new ValueTask(TypedResults.Problem(statusCode: StatusCodes.Status429TooManyRequests, title: "Too many requests", extensions: new Dictionary<string, object?> { ["problem"] = "RateLimited" }).ExecuteAsync(context.HttpContext));
    }

    public static RateLimitPartition<string> Partition(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var options = context.RequestServices.GetRequiredService<IOptions<RateOptions>>().Value;
        return RateLimitPartition.GetFixedWindowLimiter(ClientKey(context) ?? RatePolicy, _ => new FixedWindowRateLimiterOptions { PermitLimit = options.RequestsPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
    }

    public static string? ClientKey(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Connection.RemoteIpAddress?.ToString();
    }
}
