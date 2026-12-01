using System.ComponentModel.DataAnnotations;
using Inventory.Api;
using Microsoft.Extensions.Options;

namespace Inventory.Tests;

internal static class SnapshotChecks
{
    public static bool IsValid(SnapshotOptions options) => Validator.TryValidateObject(options, new ValidationContext(options), null, true);

    public static SnapshotCache Cache(TimeProvider time, int cacheSeconds) => new SnapshotCache(time, Options.Create(new SnapshotOptions { CacheSeconds = cacheSeconds }));

    public static SnapshotDeadline Deadline(TimeProvider time, int timeoutMs) => new SnapshotDeadline(time, Options.Create(new SnapshotOptions { SnapshotTimeoutMs = timeoutMs }));

    public static SnapshotSource Source(ISnapshotReader reader, TimeProvider time, int cacheSeconds, RefreshGate gate) => new SnapshotSource(reader, Cache(time, cacheSeconds), gate, Deadline(time, 120000));
}
