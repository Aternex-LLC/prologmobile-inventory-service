using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Inventory.Api;

internal static class HostServices
{
    public static void AddHostPolicies(WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Host.UseDefaultServiceProvider(HostPolicies.ValidateServices);
        builder.WebHost.ConfigureKestrel(HostPolicies.Server);
        builder.Services.AddOptions<RateOptions>().BindConfiguration(RateOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        builder.Services.AddRateLimiter(HostPolicies.Limits);
    }
}
