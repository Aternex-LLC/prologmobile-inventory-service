using System.ComponentModel.DataAnnotations;

namespace Inventory.Api;

internal sealed class SnapshotOptions
{
    public const string SectionName = "Snapshot";

    [Range(0, 86400)]
    public int CacheSeconds { get; set; } = 60;

    [Range(1000, 3600000)]
    public int SnapshotTimeoutMs { get; set; } = 120000;
}
