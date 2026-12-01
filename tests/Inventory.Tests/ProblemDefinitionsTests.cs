using Inventory.Api;

namespace Inventory.Tests;

public sealed class ProblemDefinitionsTests
{
    [Fact]
    public void Valid_definition_accepts_defined_boundaries_and_rejects_adjacent_values()
    {
        Assert.Equal(nameof(Problem.UpstreamStatus), ProblemDefinitions.ValidDefinition(Problem.UpstreamStatus).Code);
        Assert.Equal(nameof(Problem.UnexpectedError), ProblemDefinitions.ValidDefinition(Problem.UnexpectedError).Code);
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemDefinitions.ValidDefinition((Problem)((int)Problem.UpstreamStatus - 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemDefinitions.ValidDefinition((Problem)((int)Problem.UnexpectedError + 1)));
    }

    [Fact]
    public void Every_defined_problem_has_a_definition()
    {
        foreach (var problem in Enum.GetValues<Problem>())
        {
            Assert.Equal(problem.ToString(), ProblemDefinitions.ValidDefinition(problem).Code);
            Assert.Equal(ProblemDefinitions.StatusFor(problem), ProblemDefinitions.ValidDefinition(problem).Status);
        }
    }

    [Fact]
    public void The_highest_defined_problem_uses_the_fallback_and_undefined_values_are_rejected()
    {
        Assert.Equal((500, nameof(Problem.UnexpectedError), "An error occurred while processing your request.", false), ProblemDefinitions.ValidDefinition(Problem.UnexpectedError));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemDefinitions.ValidDefinition((Problem)int.MaxValue));
    }
}
