using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace SignalStore.Client.Tests.Resuming;

public sealed class LogForTests : ILogger<SignalStoreClient>
{
    readonly ConcurrentQueue<string> _messages = new();

    public IReadOnlyCollection<string> Messages => _messages;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => _messages.Enqueue(formatter(state, exception));
}
