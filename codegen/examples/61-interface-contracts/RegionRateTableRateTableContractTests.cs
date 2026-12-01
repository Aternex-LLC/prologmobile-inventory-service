using Examples.Contracts;

namespace Examples.Contracts.Tests;

public sealed class RegionRateTableRateTableContractTests : RateTableContract
{
    protected override IRateTable CreateSubject() => new RegionRateTable();
}
