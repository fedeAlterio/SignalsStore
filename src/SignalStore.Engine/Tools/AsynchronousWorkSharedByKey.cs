using System.Collections.Concurrent;

namespace SignalStore.Engine.Tools;

public sealed class AsynchronousWorkSharedByKey<TKey> where TKey : notnull
{
    readonly ConcurrentDictionary<TKey, Lazy<Task>> _runningWorkByKey = new();

    public Task RunOrJoinTheRunning(TKey key, Func<Task> work, CancellationToken cancellationToken) =>
        _runningWorkByKey
            .GetOrAdd(key, new Lazy<Task>(() => Task.Run(() => RunAndForget(key, work), CancellationToken.None)))
            .Value
            .WaitAsync(cancellationToken);

    async Task RunAndForget(TKey key, Func<Task> work)
    {
        try
        {
            await work();
        }
        finally
        {
            _runningWorkByKey.TryRemove(key, out _);
        }
    }
}
