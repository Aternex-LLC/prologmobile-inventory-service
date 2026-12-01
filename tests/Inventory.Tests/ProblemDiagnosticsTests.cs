using Inventory.Api;

namespace Inventory.Tests;

public sealed class ProblemDiagnosticsTests
{
    [Fact]
    public void Every_defined_problem_is_described()
    {
        foreach (var problem in Enum.GetValues<Problem>())
        {
            Assert.Equal(problem.ToString(), ProblemDiagnostics.Describe(new CollectFailed(problem, 0, 0, 0)));
        }
    }

    [Fact]
    public void Every_defined_problem_is_described_with_context_when_applicable()
    {
        foreach (var problem in Enum.GetValues<Problem>())
        {
            Assert.Equal((ProblemDefinitions.HasContext(problem) ? problem.ToString() + " at page 2, record 7, upstream status 503" : problem.ToString()), ProblemDiagnostics.Describe(new CollectFailed(problem, 2, 7, 503)));
        }
    }

    [Fact]
    public void Contextual_problem_includes_all_context()
    {
        Assert.Equal("UpstreamStatus at page 2, record 7, upstream status 503", ProblemDiagnostics.Describe(new CollectFailed(Problem.UpstreamStatus, 2, 7, 503)));
    }

    [Fact]
    public void ProblemDiagnostics_Describe_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ProblemDiagnostics.Describe(null!));
    }

    [Fact]
    public void ProblemDiagnostics_Describe_new_CollectFailed_Problem_999_0_0_0_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemDiagnostics.Describe(new CollectFailed((Problem)999, 0, 0, 0)));
    }

    [Fact]
    public void ProblemDiagnostics_Describe_new_CollectFailed_Problem_UpstreamStatus_1_1_1_is_UpstreamStatus_at_page_1_record_1_upstream_status_1()
    {
        Assert.Equal("UpstreamStatus at page 1, record 1, upstream status 1", ProblemDiagnostics.Describe(new CollectFailed(Problem.UpstreamStatus, 1, 1, 1)));
    }

    [Fact]
    public void ProblemDiagnostics_Describe_new_CollectFailed_Problem_UpstreamStatus_minus_1_minus_1_minus_1_is_UpstreamStatus()
    {
        Assert.Equal("UpstreamStatus", ProblemDiagnostics.Describe(new CollectFailed(Problem.UpstreamStatus, -1, -1, -1)));
    }

    [Fact]
    public void ProblemDiagnostics_Describe_new_CollectFailed_Problem_SnapshotTimeout_0_0_0_is_SnapshotTimeout()
    {
        Assert.Equal("SnapshotTimeout", ProblemDiagnostics.Describe(new CollectFailed(Problem.SnapshotTimeout, 0, 0, 0)));
    }

    [Fact]
    public void ProblemDiagnostics_Describe_new_CollectFailed_Problem_UpstreamStatus_2_7_503_is_UpstreamStatus_at_page_2_record_7_upstream_status_503()
    {
        Assert.Equal("UpstreamStatus at page 2, record 7, upstream status 503", ProblemDiagnostics.Describe(new CollectFailed(Problem.UpstreamStatus, 2, 7, 503)));
    }

    [Fact]
    public void ProblemDiagnostics_Describe_new_CollectFailed_Problem_ValueOverflow_2_7_503_is_ValueOverflow()
    {
        Assert.Equal("ValueOverflow", ProblemDiagnostics.Describe(new CollectFailed(Problem.ValueOverflow, 2, 7, 503)));
    }
}
