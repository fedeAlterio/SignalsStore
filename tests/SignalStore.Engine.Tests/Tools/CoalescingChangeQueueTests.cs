using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Tests.Tools;

public sealed class CoalescingChangeQueueTests
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Changes_published_before_reading_arrive_together_keeping_the_latest_per_key()
    {
        var queue = new CoalescingChangeQueue<string, int>();
        using var lifetime = new CancellationTokenSource(TestTimeouts.StreamLifetime);
        await using var batches = queue.ReadPendingChangesAsync(lifetime.Token).GetAsyncEnumerator();

        queue.Publish("a", 1);
        queue.Publish("b", 2);
        queue.Publish("a", 3);

        Assert.True(await batches.MoveNextAsync());
        Assert.Equal([3, 2], batches.Current);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_change_published_after_a_read_arrives_in_the_next_batch()
    {
        var queue = new CoalescingChangeQueue<string, int>();
        using var lifetime = new CancellationTokenSource(TestTimeouts.StreamLifetime);
        await using var batches = queue.ReadPendingChangesAsync(lifetime.Token).GetAsyncEnumerator();
        queue.Publish("a", 1);
        await batches.MoveNextAsync();

        queue.Publish("a", 2);

        Assert.True(await batches.MoveNextAsync());
        Assert.Equal([2], batches.Current);
    }
}
