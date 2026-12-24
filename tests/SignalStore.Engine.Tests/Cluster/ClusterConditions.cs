using System.Diagnostics;

namespace SignalStore.Engine.Tests.Cluster;

public static class ClusterConditions
{
    static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(10);

    public static async Task WaitUntil(Func<ValueTask<bool>> condition, string whatIsAwaited)
    {
        var waiting = Stopwatch.StartNew();
        while (!await condition())
        {
            if (waiting.Elapsed > LongestWait)
            {
                throw new TimeoutException($"Still waiting after {LongestWait.TotalSeconds} s: {whatIsAwaited}.");
            }

            await Task.Yield();
        }
    }
}
