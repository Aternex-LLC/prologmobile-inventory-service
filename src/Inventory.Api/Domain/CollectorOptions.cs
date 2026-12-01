using System.ComponentModel.DataAnnotations;

namespace Inventory.Api;

internal sealed class CollectorOptions
{
    public const string SectionName = "Collector";

    [Range(PageRules.MinPageSize, PageRules.MaxPageSize)]
    public int PageSize { get; set; } = 25;

    [Range(1, 1000000)]
    public int MaxPages { get; set; } = 1000;
}
