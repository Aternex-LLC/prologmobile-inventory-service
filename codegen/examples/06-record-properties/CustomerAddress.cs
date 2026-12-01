using System.Diagnostics;

namespace Examples.Records;

[DebuggerDisplay("{City}, {Country}")]
public sealed record CustomerAddress
{
    public required string Street { get; init; }

    public required string City { get; init; }

    public string Country { get; init; } = "US";
}
