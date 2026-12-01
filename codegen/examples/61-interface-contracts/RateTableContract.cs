using Examples.Contracts;

namespace Examples.Contracts.Tests;

public abstract class RateTableContract
{
    protected abstract IRateTable CreateSubject();

    [Fact]
    public void RateFor_EU_0m()
    {
        var subject = CreateSubject();
        Assert.True(subject.RateFor("EU") > 0m);
    }

    [Fact]
    public void RateFor_MARS_throws_KeyNotFoundException()
    {
        var subject = CreateSubject();
        Assert.Throws<KeyNotFoundException>(() => subject.RateFor("MARS"));
    }

    [Fact]
    public void Rates_ignore_case()
    {
        var subject = CreateSubject();
        Assert.Equal(subject.RateFor("EU"), subject.RateFor("eu"));
    }
}
