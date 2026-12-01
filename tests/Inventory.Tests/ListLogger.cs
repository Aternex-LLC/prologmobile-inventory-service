using Microsoft.Extensions.Logging;

namespace Inventory.Tests;

internal sealed class ListLogger<T> : ILogger<T>
{
    public List<string> Messages { get; } = [];

    public List<LogLevel> Levels { get; } = [];

    public List<Exception?> Exceptions { get; } = [];

    public List<IReadOnlyList<KeyValuePair<string, object?>>> States { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        States.Add(state is IReadOnlyList<KeyValuePair<string, object?>> fields ? [.. fields] : []);
        Messages.Add(formatter(state, exception));
        Levels.Add(logLevel);
        Exceptions.Add(exception);
    }
}
