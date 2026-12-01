using Inventory.Api;

namespace Inventory.Tests;

public sealed class UpstreamProblemsTests
{
    [Fact]
    public void UpstreamProblems_For_UpstreamFailure_Unreachable_is_Problem_UpstreamUnreachable()
    {
        Assert.Equal(Problem.UpstreamUnreachable, UpstreamProblems.For(UpstreamFailure.Unreachable));
    }

    [Fact]
    public void UpstreamProblems_For_UpstreamFailure_TimedOut_is_Problem_UpstreamTimeout()
    {
        Assert.Equal(Problem.UpstreamTimeout, UpstreamProblems.For(UpstreamFailure.TimedOut));
    }

    [Fact]
    public void UpstreamProblems_For_UpstreamFailure_Saturated_is_Problem_Saturated()
    {
        Assert.Equal(Problem.Saturated, UpstreamProblems.For(UpstreamFailure.Saturated));
    }

    [Fact]
    public void Every_upstream_failure_maps_to_its_expected_problem()
    {
        var cases = new (UpstreamFailure Failure, Problem Expected)[] { (UpstreamFailure.Unreachable, Problem.UpstreamUnreachable), (UpstreamFailure.TimedOut, Problem.UpstreamTimeout), (UpstreamFailure.Saturated, Problem.Saturated) };
        Assert.True(cases.Select(x => x.Failure).Order().SequenceEqual(Enum.GetValues<UpstreamFailure>().Order()));
        foreach (var item in cases)
        {
            Assert.Equal(item.Expected, UpstreamProblems.For(item.Failure));
        }
    }

    [Fact]
    public void UpstreamProblems_For_UpstreamFailure_99_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UpstreamProblems.For((UpstreamFailure)99));
    }
}
