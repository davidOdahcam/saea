using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Saea.Api.IntegrationTests.Infrastructure;

public sealed record CapturedLog(
    string Category,
    EventId EventId,
    LogLevel Level,
    string Message,
    IReadOnlyDictionary<string, object?> Properties,
    IReadOnlyDictionary<string, object?> Scopes);

public sealed class LogCollector : ILoggerProvider, ISupportExternalScope
{
    private readonly ConcurrentQueue<CapturedLog> _entries = new();
    private IExternalScopeProvider _scopes = new LoggerExternalScopeProvider();

    public IEnumerable<CapturedLog> Entries => _entries;

    public ILogger CreateLogger(string categoryName) => new CollectingLogger(this, categoryName);

    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopes = scopeProvider;

    public void Dispose()
    {
    }

    private static Dictionary<string, object?> PropertiesOf(object? state)
        => state is IEnumerable<KeyValuePair<string, object?>> pairs ? pairs.ToDictionary(pair => pair.Key, pair => pair.Value) : [];

    private sealed class CollectingLogger(LogCollector owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => owner._scopes.Push(state);

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var scopes = new Dictionary<string, object?>();
            owner._scopes.ForEachScope((scope, values) =>
            {
                foreach (var (key, value) in PropertiesOf(scope))
                    values[key] = value;
            }, scopes);
            owner._entries.Enqueue(new CapturedLog(category, eventId, logLevel, formatter(state, exception), PropertiesOf(state), scopes));
        }
    }
}
