using System.ComponentModel.DataAnnotations;

namespace Inventory.Api;

internal sealed class UpstreamOptions
{
    public const string SectionName = "Upstream";

    [Required]
    public Uri? BaseUrl { get; set; }

    [Required]
    public string? ApiKey { get; set; }

    [Required]
    public string ApiKeyHeader { get; set; } = "X-Api-Key";

    [Range(10, 60000)]
    public int AttemptTimeoutMs { get; set; } = 5000;

    [Range(100, 600000)]
    public int TotalTimeoutMs { get; set; } = 30000;

    [Range(1, 10000)]
    public int RetryDelayMs { get; set; } = 200;

    [Range(1, 10)]
    public int MaxRetryAttempts { get; set; } = 3;

    [Range(2, 100000)]
    public int CircuitMinimumThroughput { get; set; } = 100;

    [Range(1, 10000)]
    public int ConcurrencyLimit { get; set; } = 1000;

    [Range(1024, 104857600)]
    public int MaxResponseBytes { get; set; } = 1048576;
}
