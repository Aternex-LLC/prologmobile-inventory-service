using Examples.Contracts;

namespace Examples.Contracts.Tests;

public sealed class FlatRateTableRateTableContractTests : RateTableContract
{
    protected override IRateTable CreateSubject() => new FlatRateTable();
}
