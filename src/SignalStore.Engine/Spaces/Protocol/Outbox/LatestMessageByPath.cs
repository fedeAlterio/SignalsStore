using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Spaces.Protocol.Outbox;

public sealed class LatestMessageByPath<TMessage>(Func<TMessage, VariablePath> pathOf, Func<TMessage, TMessage, TMessage> olderFollowedByNewer)
{
    readonly Dictionary<VariablePath, TMessage> _messagesByPath = [];

    public bool IsEmpty => _messagesByPath.Count == 0;

    public void Add(TMessage newer)
    {
        var path = pathOf(newer);
        _messagesByPath[path] = _messagesByPath.TryGetValue(path, out var older) ? olderFollowedByNewer(older, newer) : newer;
    }

    public IReadOnlyList<TMessage> TakeEverything()
    {
        IReadOnlyList<TMessage> taken = [.. _messagesByPath.Values];
        _messagesByPath.Clear();
        return taken;
    }

    public void PutBackUnderTheNewer(IReadOnlyList<TMessage> undelivered)
    {
        foreach (var older in undelivered)
        {
            var path = pathOf(older);
            _messagesByPath[path] = _messagesByPath.TryGetValue(path, out var newer) ? olderFollowedByNewer(older, newer) : older;
        }
    }
}
