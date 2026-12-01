namespace Inventory.Api;

internal static class ProblemDiagnostics
{
    public static string Describe(CollectFailed failed)
    {
        ArgumentNullException.ThrowIfNull(failed);
        if (!ProblemDefinitions.HasContext(failed.Problem))
        {
            return failed.Problem.ToString();
        }

        return failed.Problem.ToString() + PagePart(failed.Page) + RecordPart(failed.RecordId) + StatusPart(failed.Status);
    }

    private static string PagePart(int page) => page > 0 ? $" at page {page}" : "";

    private static string RecordPart(int recordId) => recordId > 0 ? $", record {recordId}" : "";

    private static string StatusPart(int status) => status > 0 ? $", upstream status {status}" : "";
}
