using System.ComponentModel.DataAnnotations;

namespace Inventory.Api;

internal sealed class RateOptions
{
    public const string SectionName = "Host";

    [Range(1, 100000)]
    public int RequestsPerMinute { get; set; } = 60;
}
