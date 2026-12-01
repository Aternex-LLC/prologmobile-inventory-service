namespace Inventory.Api;

internal enum Problem : int
{
    UpstreamStatus = 1,
    UpstreamUnreachable = 2,
    UpstreamTimeout = 3,
    BadBody = 4,
    PageMismatch = 5,
    InvalidRecord = 6,
    ConflictingRecord = 7,
    CountMismatch = 8,
    ValueOverflow = 9,
    Saturated = 10,
    TooManyPages = 11,
    SnapshotTimeout = 12,
    UnexpectedError = 13
}
