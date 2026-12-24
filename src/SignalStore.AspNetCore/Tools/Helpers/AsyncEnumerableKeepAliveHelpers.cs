using System.Runtime.CompilerServices;

namespace SignalStore.AspNetCore.Tools.Helpers;

public static class AsyncEnumerableKeepAliveHelpers
{
    extension<T>(IAsyncEnumerable<T> items)
    {
        public async IAsyncEnumerable<T> WithAKeepAliveAtEverySilenceOf(TimeSpan silence, T keepAlive, TimeProvider timeProvider, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            using var readerLeft = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            await using var source = items.GetAsyncEnumerator(readerLeft.Token);
            var nextItem = Task.FromResult(false);
            try
            {
                while (true)
                {
                    nextItem = source.MoveNextAsync().AsTask();
                    while (!await nextItem.CompletesWithin(silence, timeProvider, cancellationToken))
                    {
                        yield return keepAlive;
                    }

                    if (!await nextItem)
                    {
                        yield break;
                    }

                    yield return source.Current;
                }
            }
            finally
            {
                await readerLeft.CancelAsync();
                await ((Task)nextItem).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    static async ValueTask<bool> CompletesWithin(this Task task, TimeSpan limit, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        if (task.IsCompleted)
        {
            return true;
        }

        using var taskCompleted = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var firstToComplete = await Task.WhenAny(task, Task.Delay(limit, timeProvider, taskCompleted.Token));
        await taskCompleted.CancelAsync();
        cancellationToken.ThrowIfCancellationRequested();
        return firstToComplete == task;
    }
}
