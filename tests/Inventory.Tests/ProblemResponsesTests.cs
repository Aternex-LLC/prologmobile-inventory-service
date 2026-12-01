using Inventory.Api;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Tests;

public sealed class ProblemResponsesTests
{
    [Fact]
    public void Every_defined_problem_maps_and_describes_consistently()
    {
        foreach (var problem in Enum.GetValues<Problem>())
        {
            var definition = ProblemDefinitions.ValidDefinition(problem);
            var result = (ProblemHttpResult)ProblemResponses.Render(problem);
            Assert.Equal(definition.Status, result.StatusCode);
            Assert.Equal(definition.Title, result.ProblemDetails.Title);
            Assert.Equal((object?)problem.ToString(), result.ProblemDetails.Extensions["problem"]);
            Assert.Equal(definition.Status, ProblemResponses.StatusFor(problem));
            Assert.Equal(definition.HasContext, ProblemResponses.HasContext(problem));
            Assert.Equal((definition.HasContext ? problem.ToString() + " at page 1, record 2, upstream status 503" : problem.ToString()), ProblemDiagnostics.Describe(new CollectFailed(problem, 1, 2, 503)));
        }
    }

    [Fact]
    public void Undefined_problem_is_rejected_by_every_mapping_path()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemDefinitions.ValidDefinition((Problem)999));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemDefinitions.StatusFor((Problem)999));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemDefinitions.HasContext((Problem)999));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemResponses.Render((Problem)999));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemResponses.StatusFor((Problem)999));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemResponses.HasContext((Problem)999));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemDiagnostics.Describe(new CollectFailed((Problem)999, 1, 2, 503)));
    }

    [Fact]
    public void Adjacent_undefined_problems_are_rejected_by_every_mapping_path()
    {
        foreach (var problem in new[] { (Problem)0, (Problem)14 })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ProblemDefinitions.ValidDefinition(problem));
            Assert.Throws<ArgumentOutOfRangeException>(() => ProblemDefinitions.StatusFor(problem));
            Assert.Throws<ArgumentOutOfRangeException>(() => ProblemDefinitions.HasContext(problem));
            Assert.Throws<ArgumentOutOfRangeException>(() => ProblemResponses.Render(problem));
            Assert.Throws<ArgumentOutOfRangeException>(() => ProblemResponses.StatusFor(problem));
            Assert.Throws<ArgumentOutOfRangeException>(() => ProblemResponses.HasContext(problem));
            Assert.Throws<ArgumentOutOfRangeException>(() => ProblemDiagnostics.Describe(new CollectFailed(problem, 1, 2, 503)));
        }
    }

    [Fact]
    public void Numeric_boundary_problems_are_accepted()
    {
        Assert.Equal(nameof(Problem.UpstreamStatus), ProblemDefinitions.ValidDefinition((Problem)1).Code);
        Assert.Equal(nameof(Problem.UnexpectedError), ProblemDefinitions.ValidDefinition((Problem)13).Code);
        Assert.Equal(502, ((ProblemHttpResult)ProblemResponses.Render((Problem)1)).StatusCode);
        Assert.Equal(500, ((ProblemHttpResult)ProblemResponses.Render((Problem)13)).StatusCode);
        Assert.Equal(502, ProblemResponses.StatusFor((Problem)1));
        Assert.Equal(500, ProblemResponses.StatusFor((Problem)13));
        Assert.True(ProblemResponses.HasContext((Problem)1));
        Assert.False(ProblemResponses.HasContext((Problem)13));
        Assert.Equal("UpstreamStatus at page 1, record 2, upstream status 503", ProblemDiagnostics.Describe(new CollectFailed((Problem)1, 1, 2, 503)));
        Assert.Equal("UnexpectedError", ProblemDiagnostics.Describe(new CollectFailed((Problem)13, 1, 2, 503)));
    }

    [Fact]
    public void First_and_last_defined_problems_pass_the_guards()
    {
        Assert.True(ProblemResponses.HasContext(Problem.UpstreamStatus));
        Assert.Equal(502, ((ProblemHttpResult)ProblemResponses.Render(Problem.UpstreamStatus)).StatusCode);
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.UpstreamStatus));
        Assert.False(ProblemResponses.HasContext(Problem.UnexpectedError));
        Assert.Equal(500, ((ProblemHttpResult)ProblemResponses.Render(Problem.UnexpectedError)).StatusCode);
        Assert.Equal(500, ProblemResponses.StatusFor(Problem.UnexpectedError));
        Assert.Equal("UpstreamStatus at page 1, record 2, upstream status 503", ProblemDiagnostics.Describe(new CollectFailed(Problem.UpstreamStatus, 1, 2, 503)));
    }

    [Fact]
    public void Problem_titles_distinguish_upstream_failures_capacity_and_timeouts()
    {
        Assert.Equal("The inventory could not be read completely", ((ProblemHttpResult)ProblemResponses.Render(Problem.BadBody)).ProblemDetails.Title);
        Assert.Equal("The inventory service is at capacity", ((ProblemHttpResult)ProblemResponses.Render(Problem.Saturated)).ProblemDetails.Title);
        Assert.Equal("The inventory request timed out", ((ProblemHttpResult)ProblemResponses.Render(Problem.UpstreamTimeout)).ProblemDetails.Title);
        Assert.Equal("The inventory request timed out", ((ProblemHttpResult)ProblemResponses.Render(Problem.SnapshotTimeout)).ProblemDetails.Title);
    }

    [Fact]
    public void A_problem_response_carries_only_the_problem_code()
    {
        var result = (ProblemHttpResult)ProblemResponses.Render(Problem.ConflictingRecord);
        Assert.Equal(502, result.StatusCode);
        Assert.True(result.ProblemDetails.Extensions.Keys.ToArray().SequenceEqual(new[] { "problem" }));
        Assert.Equal((object?)"ConflictingRecord", result.ProblemDetails.Extensions["problem"]);
        Assert.Null(result.ProblemDetails.Detail);
    }

    [Fact]
    public void Page_record_and_count_mismatches_render_their_status_and_code()
    {
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.PageMismatch));
        Assert.Equal(502, ((ProblemHttpResult)ProblemResponses.Render(Problem.PageMismatch)).StatusCode);
        Assert.Equal((object?)"PageMismatch", ((ProblemHttpResult)ProblemResponses.Render(Problem.PageMismatch)).ProblemDetails.Extensions["problem"]);
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.InvalidRecord));
        Assert.Equal(502, ((ProblemHttpResult)ProblemResponses.Render(Problem.InvalidRecord)).StatusCode);
        Assert.Equal((object?)"InvalidRecord", ((ProblemHttpResult)ProblemResponses.Render(Problem.InvalidRecord)).ProblemDetails.Extensions["problem"]);
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.CountMismatch));
        Assert.Equal(502, ((ProblemHttpResult)ProblemResponses.Render(Problem.CountMismatch)).StatusCode);
        Assert.Equal((object?)"CountMismatch", ((ProblemHttpResult)ProblemResponses.Render(Problem.CountMismatch)).ProblemDetails.Extensions["problem"]);
        Assert.Equal("PageMismatch at page 3", ProblemDiagnostics.Describe(new CollectFailed(Problem.PageMismatch, 3, 0, 0)));
        Assert.Equal("InvalidRecord at page 3, record 17", ProblemDiagnostics.Describe(new CollectFailed(Problem.InvalidRecord, 3, 17, 0)));
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.ConflictingRecord));
        Assert.Equal(502, ((ProblemHttpResult)ProblemResponses.Render(Problem.ConflictingRecord)).StatusCode);
        Assert.Equal((object?)"ConflictingRecord", ((ProblemHttpResult)ProblemResponses.Render(Problem.ConflictingRecord)).ProblemDetails.Extensions["problem"]);
        Assert.Equal("ConflictingRecord at page 3, record 17", ProblemDiagnostics.Describe(new CollectFailed(Problem.ConflictingRecord, 3, 17, 0)));
        Assert.Equal("CountMismatch at page 3", ProblemDiagnostics.Describe(new CollectFailed(Problem.CountMismatch, 3, 0, 0)));
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.TooManyPages));
        Assert.Equal(502, ((ProblemHttpResult)ProblemResponses.Render(Problem.TooManyPages)).StatusCode);
        Assert.Equal((object?)"TooManyPages", ((ProblemHttpResult)ProblemResponses.Render(Problem.TooManyPages)).ProblemDetails.Extensions["problem"]);
        Assert.Equal("TooManyPages at page 1", ProblemDiagnostics.Describe(new CollectFailed(Problem.TooManyPages, 1, 0, 0)));
    }

    [Fact]
    public void Every_problem_definition_has_its_expected_status_code_and_context()
    {
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.UpstreamStatus));
        Assert.Equal((object?)"UpstreamStatus", ((ProblemHttpResult)ProblemResponses.Render(Problem.UpstreamStatus)).ProblemDetails.Extensions["problem"]);
        Assert.Equal("The inventory could not be read completely", ((ProblemHttpResult)ProblemResponses.Render(Problem.UpstreamStatus)).ProblemDetails.Title);
        Assert.True(ProblemResponses.HasContext(Problem.UpstreamStatus));
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.UpstreamUnreachable));
        Assert.Equal((object?)"UpstreamUnreachable", ((ProblemHttpResult)ProblemResponses.Render(Problem.UpstreamUnreachable)).ProblemDetails.Extensions["problem"]);
        Assert.Equal("The inventory could not be read completely", ((ProblemHttpResult)ProblemResponses.Render(Problem.UpstreamUnreachable)).ProblemDetails.Title);
        Assert.True(ProblemResponses.HasContext(Problem.UpstreamUnreachable));
        Assert.Equal(504, ProblemResponses.StatusFor(Problem.UpstreamTimeout));
        Assert.Equal((object?)"UpstreamTimeout", ((ProblemHttpResult)ProblemResponses.Render(Problem.UpstreamTimeout)).ProblemDetails.Extensions["problem"]);
        Assert.Equal("The inventory request timed out", ((ProblemHttpResult)ProblemResponses.Render(Problem.UpstreamTimeout)).ProblemDetails.Title);
        Assert.True(ProblemResponses.HasContext(Problem.UpstreamTimeout));
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.BadBody));
        Assert.Equal((object?)"BadBody", ((ProblemHttpResult)ProblemResponses.Render(Problem.BadBody)).ProblemDetails.Extensions["problem"]);
        Assert.Equal("The inventory could not be read completely", ((ProblemHttpResult)ProblemResponses.Render(Problem.BadBody)).ProblemDetails.Title);
        Assert.True(ProblemResponses.HasContext(Problem.BadBody));
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.PageMismatch));
        Assert.Equal((object?)"PageMismatch", ((ProblemHttpResult)ProblemResponses.Render(Problem.PageMismatch)).ProblemDetails.Extensions["problem"]);
        Assert.Equal("The inventory could not be read completely", ((ProblemHttpResult)ProblemResponses.Render(Problem.PageMismatch)).ProblemDetails.Title);
        Assert.True(ProblemResponses.HasContext(Problem.PageMismatch));
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.InvalidRecord));
        Assert.Equal((object?)"InvalidRecord", ((ProblemHttpResult)ProblemResponses.Render(Problem.InvalidRecord)).ProblemDetails.Extensions["problem"]);
        Assert.Equal("The inventory could not be read completely", ((ProblemHttpResult)ProblemResponses.Render(Problem.InvalidRecord)).ProblemDetails.Title);
        Assert.True(ProblemResponses.HasContext(Problem.InvalidRecord));
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.ConflictingRecord));
        Assert.Equal((object?)"ConflictingRecord", ((ProblemHttpResult)ProblemResponses.Render(Problem.ConflictingRecord)).ProblemDetails.Extensions["problem"]);
        Assert.Equal("The inventory could not be read completely", ((ProblemHttpResult)ProblemResponses.Render(Problem.ConflictingRecord)).ProblemDetails.Title);
        Assert.True(ProblemResponses.HasContext(Problem.ConflictingRecord));
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.CountMismatch));
        Assert.Equal((object?)"CountMismatch", ((ProblemHttpResult)ProblemResponses.Render(Problem.CountMismatch)).ProblemDetails.Extensions["problem"]);
        Assert.Equal("The inventory could not be read completely", ((ProblemHttpResult)ProblemResponses.Render(Problem.CountMismatch)).ProblemDetails.Title);
        Assert.True(ProblemResponses.HasContext(Problem.CountMismatch));
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.ValueOverflow));
        Assert.Equal((object?)"ValueOverflow", ((ProblemHttpResult)ProblemResponses.Render(Problem.ValueOverflow)).ProblemDetails.Extensions["problem"]);
        Assert.Equal("The inventory could not be read completely", ((ProblemHttpResult)ProblemResponses.Render(Problem.ValueOverflow)).ProblemDetails.Title);
        Assert.False(ProblemResponses.HasContext(Problem.ValueOverflow));
        Assert.Equal(503, ProblemResponses.StatusFor(Problem.Saturated));
        Assert.Equal((object?)"Saturated", ((ProblemHttpResult)ProblemResponses.Render(Problem.Saturated)).ProblemDetails.Extensions["problem"]);
        Assert.Equal("The inventory service is at capacity", ((ProblemHttpResult)ProblemResponses.Render(Problem.Saturated)).ProblemDetails.Title);
        Assert.True(ProblemResponses.HasContext(Problem.Saturated));
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.TooManyPages));
        Assert.Equal((object?)"TooManyPages", ((ProblemHttpResult)ProblemResponses.Render(Problem.TooManyPages)).ProblemDetails.Extensions["problem"]);
        Assert.Equal("The inventory could not be read completely", ((ProblemHttpResult)ProblemResponses.Render(Problem.TooManyPages)).ProblemDetails.Title);
        Assert.True(ProblemResponses.HasContext(Problem.TooManyPages));
        Assert.Equal(504, ProblemResponses.StatusFor(Problem.SnapshotTimeout));
        Assert.Equal((object?)"SnapshotTimeout", ((ProblemHttpResult)ProblemResponses.Render(Problem.SnapshotTimeout)).ProblemDetails.Extensions["problem"]);
        Assert.Equal("The inventory request timed out", ((ProblemHttpResult)ProblemResponses.Render(Problem.SnapshotTimeout)).ProblemDetails.Title);
        Assert.False(ProblemResponses.HasContext(Problem.SnapshotTimeout));
    }

    [Fact]
    public void Unexpected_error_definition_has_its_expected_status_code_title_and_context()
    {
        var result = (ProblemHttpResult)ProblemResponses.Render(Problem.UnexpectedError);
        Assert.Equal(500, result.StatusCode);
        Assert.Equal(500, ProblemResponses.StatusFor(Problem.UnexpectedError));
        Assert.Equal((object?)"UnexpectedError", result.ProblemDetails.Extensions["problem"]);
        Assert.Equal("An error occurred while processing your request.", result.ProblemDetails.Title);
        Assert.False(ProblemResponses.HasContext(Problem.UnexpectedError));
        Assert.Equal("UnexpectedError", ProblemDiagnostics.Describe(new CollectFailed(Problem.UnexpectedError, 1, 1, 1)));
    }

    [Fact]
    public void Invalid_problem_codes_are_rejected_by_the_context_lookup()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemResponses.HasContext((Problem)999));
    }

    [Fact]
    public void Missing_problem_is_rejected_by_the_context_lookup()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemResponses.HasContext((Problem)0));
    }

    [Fact]
    public void ProblemResponses_Render_Problem_999_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemResponses.Render((Problem)999));
    }

    [Fact]
    public void ProblemResponses_Render_Problem_0_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemResponses.Render((Problem)0));
    }

    [Fact]
    public void ProblemResponses_StatusFor_Problem_999_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemResponses.StatusFor((Problem)999));
    }

    [Fact]
    public void ProblemResponses_StatusFor_Problem_0_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemResponses.StatusFor((Problem)0));
    }

    [Fact]
    public void ProblemResponses_StatusFor_Problem_BadBody_is_502()
    {
        Assert.Equal(502, ProblemResponses.StatusFor(Problem.BadBody));
    }

    [Fact]
    public void ProblemResponses_StatusFor_Problem_Saturated_is_503()
    {
        Assert.Equal(503, ProblemResponses.StatusFor(Problem.Saturated));
    }

    [Fact]
    public void ProblemResponses_StatusFor_Problem_UpstreamTimeout_is_504()
    {
        Assert.Equal(504, ProblemResponses.StatusFor(Problem.UpstreamTimeout));
    }

    [Fact]
    public void ProblemResponses_StatusFor_Problem_SnapshotTimeout_is_504()
    {
        Assert.Equal(504, ProblemResponses.StatusFor(Problem.SnapshotTimeout));
    }

    [Fact]
    public void ProblemDiagnostics_Describe_new_CollectFailed_Problem_UpstreamStatus_4_0_500_is_UpstreamStatus_at_page_4_upstream_status_500()
    {
        Assert.Equal("UpstreamStatus at page 4, upstream status 500", ProblemDiagnostics.Describe(new CollectFailed(Problem.UpstreamStatus, 4, 0, 500)));
    }

    [Fact]
    public void ProblemDiagnostics_Describe_new_CollectFailed_Problem_ConflictingRecord_2_17_0_is_ConflictingRecord_at_page_2_record_17()
    {
        Assert.Equal("ConflictingRecord at page 2, record 17", ProblemDiagnostics.Describe(new CollectFailed(Problem.ConflictingRecord, 2, 17, 0)));
    }

    [Fact]
    public void ProblemDiagnostics_Describe_new_CollectFailed_Problem_ValueOverflow_0_0_0_is_ValueOverflow()
    {
        Assert.Equal("ValueOverflow", ProblemDiagnostics.Describe(new CollectFailed(Problem.ValueOverflow, 0, 0, 0)));
    }

    [Fact]
    public void Context_flag_controls_whether_page_record_and_status_are_described()
    {
        Assert.False(ProblemResponses.HasContext(Problem.ValueOverflow));
        Assert.Equal("ValueOverflow", ProblemDiagnostics.Describe(new CollectFailed(Problem.ValueOverflow, 1, 1, 1)));
        Assert.False(ProblemResponses.HasContext(Problem.SnapshotTimeout));
        Assert.Equal("SnapshotTimeout", ProblemDiagnostics.Describe(new CollectFailed(Problem.SnapshotTimeout, 1, 1, 1)));
        Assert.True(ProblemResponses.HasContext(Problem.UpstreamStatus));
        Assert.Equal("UpstreamStatus at page 1, record 1, upstream status 1", ProblemDiagnostics.Describe(new CollectFailed(Problem.UpstreamStatus, 1, 1, 1)));
    }

    [Fact]
    public void ProblemDiagnostics_Describe_new_CollectFailed_Problem_UpstreamStatus_1_0_0_is_UpstreamStatus_at_page_1()
    {
        Assert.Equal("UpstreamStatus at page 1", ProblemDiagnostics.Describe(new CollectFailed(Problem.UpstreamStatus, 1, 0, 0)));
    }

    [Fact]
    public void ProblemDiagnostics_Describe_new_CollectFailed_Problem_UpstreamStatus_0_1_0_is_UpstreamStatus_record_1()
    {
        Assert.Equal("UpstreamStatus, record 1", ProblemDiagnostics.Describe(new CollectFailed(Problem.UpstreamStatus, 0, 1, 0)));
    }

    [Fact]
    public void ProblemDiagnostics_Describe_new_CollectFailed_Problem_UpstreamStatus_0_0_1_is_UpstreamStatus_upstream_status_1()
    {
        Assert.Equal("UpstreamStatus, upstream status 1", ProblemDiagnostics.Describe(new CollectFailed(Problem.UpstreamStatus, 0, 0, 1)));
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
    public void ProblemDiagnostics_Describe_new_CollectFailed_Problem_0_0_0_0_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemDiagnostics.Describe(new CollectFailed((Problem)0, 0, 0, 0)));
    }
}
