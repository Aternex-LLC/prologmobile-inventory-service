namespace Inventory.Api;

internal static class ProblemDefinitions
{
    private const string UpstreamFailureTitle = "The inventory could not be read completely";

    internal static int StatusFor(Problem problem) => ValidDefinition(problem).Status;

    internal static bool HasContext(Problem problem) => ValidDefinition(problem).HasContext;

    internal static (int Status, string Code, string Title, bool HasContext) ValidDefinition(Problem problem)
    {
        if (!Enum.IsDefined(problem))
        {
            throw new ArgumentOutOfRangeException(nameof(problem));
        }

        return DefinitionFor(problem);
    }

    private static (int Status, string Code, string Title, bool HasContext) DefinitionFor(Problem problem) => problem switch
    {
        Problem.UpstreamStatus => (502, nameof(Problem.UpstreamStatus), UpstreamFailureTitle, true),
        Problem.UpstreamUnreachable => (502, nameof(Problem.UpstreamUnreachable), UpstreamFailureTitle, true),
        Problem.UpstreamTimeout => (504, nameof(Problem.UpstreamTimeout), "The inventory request timed out", true),
        Problem.BadBody => (502, nameof(Problem.BadBody), UpstreamFailureTitle, true),
        Problem.PageMismatch => (502, nameof(Problem.PageMismatch), UpstreamFailureTitle, true),
        Problem.InvalidRecord => (502, nameof(Problem.InvalidRecord), UpstreamFailureTitle, true),
        Problem.ConflictingRecord => (502, nameof(Problem.ConflictingRecord), UpstreamFailureTitle, true),
        Problem.CountMismatch => (502, nameof(Problem.CountMismatch), UpstreamFailureTitle, true),
        Problem.ValueOverflow => (502, nameof(Problem.ValueOverflow), UpstreamFailureTitle, false),
        Problem.Saturated => (503, nameof(Problem.Saturated), "The inventory service is at capacity", true),
        Problem.TooManyPages => (502, nameof(Problem.TooManyPages), UpstreamFailureTitle, true),
        Problem.SnapshotTimeout => (504, nameof(Problem.SnapshotTimeout), "The inventory request timed out", false),
        _ => (500, nameof(Problem.UnexpectedError), "An error occurred while processing your request.", false),
    };
}
