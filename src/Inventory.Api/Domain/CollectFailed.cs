namespace Inventory.Api;

internal sealed record CollectFailed(Problem Problem, int Page, int RecordId, int Status, string? Transport = null) : PageResult;
