namespace Inventory.Api;

internal static class UpstreamProblems
{
    public static Problem For(UpstreamFailure failure) => failure switch
    {
        UpstreamFailure.Unreachable => Problem.UpstreamUnreachable,
        UpstreamFailure.TimedOut => Problem.UpstreamTimeout,
        UpstreamFailure.Saturated => Problem.Saturated,
        _ => throw new ArgumentOutOfRangeException(nameof(failure)),
    };
}
