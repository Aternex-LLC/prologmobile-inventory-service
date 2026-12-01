namespace Inventory.Api;

internal enum UpstreamFailure : int
{
    Unreachable = 0,
    TimedOut = 1,
    Saturated = 2
}
