using Microsoft.Extensions.Logging;

namespace Viper.test.Classes;

/// <summary>Keeps the structured properties of the last entry logged, for asserting on them.</summary>
internal sealed class CapturingLogger : ILogger
{
    public Dictionary<string, object?>? Entry { get; private set; }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        Entry = ((IEnumerable<KeyValuePair<string, object?>>)state!).ToDictionary(kv => kv.Key, kv => kv.Value);
    }
}
