using System.Runtime.CompilerServices;

namespace SignalStore.Engine.Tools;

public sealed class CoalescingChangeQueue<TKey, TChange> where TKey : notnull
{
    readonly Dictionary<TKey, TChange> _latestPendingChangeByKey = new();
    readonly CoalescedNotifications _changesArePending = new();

    public void Publish(TKey key, TChange change)
    {
        _latestPendingChangeByKey[key] = change;
        _changesArePending.Notify();
    }

    public void EndWith(Exception failure) => _changesArePending.EndWith(failure);

    public async IAsyncEnumerable<IReadOnlyList<TChange>> ReadPendingChangesAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var _ in _changesArePending.ReadAllAsync(cancellationToken))
        {
            if (_latestPendingChangeByKey.Count > 0)
            {
                yield return TakeThePendingChanges();
            }
        }
    }

    List<TChange> TakeThePendingChanges()
    {
        List<TChange> changes = [.. _latestPendingChangeByKey.Values];
        _latestPendingChangeByKey.Clear();
        return changes;
    }
}
