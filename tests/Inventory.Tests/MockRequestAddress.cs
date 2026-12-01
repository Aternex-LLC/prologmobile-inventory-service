using System.Text.RegularExpressions;
using Inventory.Mock;

namespace Inventory.Tests;

internal static class MockRequestAddress
{
    public static Uri Build(string baseAddress, string query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!System.Text.RegularExpressions.Regex.IsMatch(query, @"\A(?:\?[^#]*)?\z"))
        {
            throw new ArgumentException("Query must be empty or start with ? and contain no fragment.", nameof(query));
        }

        return new UriBuilder(baseAddress) { Path = Inventory.Mock.MockEndpoint.Route, Query = query }.Uri;
    }
}
