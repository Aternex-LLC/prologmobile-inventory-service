using Microsoft.AspNetCore.Http;

namespace Inventory.Api;

internal static class ProblemResponses
{
    public static IResult Render(Problem problem)
    {
        var definition = ProblemDefinitions.ValidDefinition(problem);
        return TypedResults.Problem(statusCode: definition.Status, title: definition.Title, extensions: new Dictionary<string, object?> { ["problem"] = definition.Code });
    }

    public static int StatusFor(Problem problem) => ProblemDefinitions.StatusFor(problem);

    internal static bool HasContext(Problem problem) => ProblemDefinitions.HasContext(problem);
}
