using System.Threading.Channels;

namespace SignalStore.Engine.Tools;

public sealed class CoalescedNotifications
{
    readonly Channel<bool> _pendingNotification = Channel.CreateBounded<bool>(new BoundedChannelOptions(1)
    {
        FullMode = BoundedChannelFullMode.DropWrite,
        SingleReader = true
    });

    public void Notify() => _pendingNotification.Writer.TryWrite(true);

    public void EndWith(Exception failure) => _pendingNotification.Writer.TryComplete(failure);

    public IAsyncEnumerable<bool> ReadAllAsync(CancellationToken cancellationToken) => _pendingNotification.Reader.ReadAllAsync(cancellationToken);
}
