using Inventory.Tests;
using Microsoft.Extensions.Logging;

namespace Inventory.Tests;

public sealed class ListLoggerTests
{
    [Fact]
    public void Log_preserves_level_and_exception()
    {
        var logger = new ListLogger<object>();
        var error = new InvalidOperationException("failure");
        logger.Log(LogLevel.Error, new EventId(1), "state", error, (state, exception) => state);
        Assert.Equal(LogLevel.Error, logger.Levels.Single());
        Assert.True(ReferenceEquals(logger.Exceptions.Single(), error));
    }
}
