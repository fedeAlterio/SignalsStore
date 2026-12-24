using System.Runtime.CompilerServices;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Streaming;

public sealed class TreeChildrenStream(SpaceSignalModel space, TreeParent parent, Func<IReadOnlyList<StreamedTreeChild>> readTheChildrenOrReject)
{
    readonly CoalescedNotifications _changesOfTheChildren = new();

    public async IAsyncEnumerable<TreeChildrenFrame> StreamFrames([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var children = readTheChildrenOrReject();
        using var listening = space.ListenToTheChildrenOf(parent, _changesOfTheChildren.Notify);
        yield return new TreeChildrenFrame(children);
        await foreach (var _ in _changesOfTheChildren.ReadAllAsync(cancellationToken))
        {
            var childrenNow = readTheChildrenOrReject();
            if (childrenNow.SequenceEqual(children))
            {
                continue;
            }

            children = childrenNow;
            yield return new TreeChildrenFrame(children);
        }
    }
}
