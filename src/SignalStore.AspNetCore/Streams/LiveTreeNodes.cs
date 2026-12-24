using System.Net.ServerSentEvents;
using R3Async;
using SignalStore.AspNetCore.Streams.Helpers;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.Engine.Tools.Helpers;

namespace SignalStore.AspNetCore.Streams;

public sealed class LiveTreeNodes(ISignalStoreSpaces spaces)
{
    public IAsyncEnumerable<SseItem<object>> Stream(Guid spaceId, IReadOnlyList<TreeParent> nodes) =>
        nodes
            .Select(node => ChildrenUntilTheNodeIsMissing(spaceId, node))
            .Merge()
            .ToAsyncEnumerableAtThePaceOfTheReader();

    AsyncObservable<SseItem<object>> ChildrenUntilTheNodeIsMissing(Guid spaceId, TreeParent node) =>
        spaces.StreamTreeChildren(spaceId, node, CancellationToken.None)
            .ToAsyncObservable()
            .Select(frame => frame.ToServerSentEventOf(node))
            .Catch(failure => failure is SignalStoreValidationException && node.Value is TheNamespaceAt missing
                ? AsyncObservable.Return(missing.ToMissingServerSentEvent()).Concat(AsyncObservable.Never<SseItem<object>>())
                : AsyncObservable.Throw<SseItem<object>>(failure));
}
