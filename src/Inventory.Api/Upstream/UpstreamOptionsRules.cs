namespace Inventory.Api;

internal static class UpstreamOptionsRules
{
    public static bool IsUsableBaseUrl(UpstreamOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.BaseUrl is null || IsSafeBase(options.BaseUrl);
    }

    private static bool IsSafeBase(Uri url) => url.IsAbsoluteUri && IsSecureScheme(url) && HasOnlyPath(url);

    private static bool IsSecureScheme(Uri url) => url.Scheme == Uri.UriSchemeHttps || (url.Scheme == Uri.UriSchemeHttp && url.IsLoopback);

    private static bool HasOnlyPath(Uri url) => url.AbsolutePath.EndsWith('/') && url.Query.Length == 0 && url.Fragment.Length == 0 && url.UserInfo.Length == 0;

    public static bool IsUsableHeader(UpstreamOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.ApiKey is null || (IsUsableKey(options.ApiKey) && CanSend(options.ApiKeyHeader, options.ApiKey));
    }

    private static bool IsUsableKey(string key) => !string.IsNullOrWhiteSpace(key) && key.All(c => c >= ' ' && c <= '~');

    private static bool CanSend(string name, string key)
    {
        try
        {
            using var probe = new HttpRequestMessage();
            probe.Headers.Add(name, key);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    public static bool HasCoherentTimeouts(UpstreamOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.AttemptTimeoutMs < options.TotalTimeoutMs;
    }
}
