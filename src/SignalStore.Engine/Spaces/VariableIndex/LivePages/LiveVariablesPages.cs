using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using R3Async;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.Engine.Spaces.VariableIndex.Search;
using SignalStore.Engine.Tools.Helpers;

namespace SignalStore.Engine.Spaces.VariableIndex.LivePages;

public sealed class LiveVariablesPages(SharedVariablePathsPages pathsPages, ISignalStoreSpaces spaces, IOptions<LiveVariablesPageOptions> options, TimeProvider timeProvider)
{
    public IAsyncEnumerable<VariablesPageFrame> Stream(Guid spaceId, VariablesPageRequest request)
    {
        var pages = pathsPages.Follow(spaceId, request);
        AsyncObservable<VariablesPageFrame>[] framesOfThePage =
        [
            pages.Select(static page => page.Total).DistinctUntilChanged().Select(static total => new VariablesPageFrame(new TotalOfTheSearch(total))),
            pages.Select(static page => page.Namespaces).DistinctUntilChanged().Select(static found => new VariablesPageFrame(new NamespacesOfThePage(found))),
            pages.Select(static page => page.Paths).DistinctUntilChanged().Select(paths => RowsAt(spaceId, paths)).Switch()
        ];
        return framesOfThePage
            .Merge()
            .ToAsyncEnumerableAtThePaceOfTheReader();
    }

    AsyncObservable<VariablesPageFrame> RowsAt(Guid spaceId, IReadOnlyList<VariablePath> paths) =>
        paths.Count == 0
            ? AnEmptyPageThatFailsWhenTheSpaceIsDeleted(spaceId).ToAsyncObservable()
            : RowsReadAgainAfterTheirGrainLostThem(spaceId, paths);

    AsyncObservable<VariablesPageFrame> RowsReadAgainAfterTheirGrainLostThem(Guid spaceId, IReadOnlyList<VariablePath> paths)
    {
        var knownRows = new RowsKnownByTheReader(paths);
        Func<AsyncObservable<VariablesPageFrame>> readAgain = () => RowsReadAgainAfterTheirGrainLostThem(spaceId, paths);
        return spaces.StreamValues(spaceId, paths, CancellationToken.None)
            .ToAsyncObservable()
            .Select(knownRows.ToPageFrame)
            .Catch(failure => failure is PathOwnedByAnotherPartitionException
                ? readAgain.AfterADelayOf(options.Value.DelayBeforeReadingLostRowsAgain, timeProvider)
                : AsyncObservable.Throw<VariablesPageFrame>(failure));
    }

    async IAsyncEnumerable<VariablesPageFrame> AnEmptyPageThatFailsWhenTheSpaceIsDeleted(Guid spaceId, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        yield return new RowsOfThePage([]);
        await foreach (var _ in spaces.StreamTreeChildren(spaceId, TheSpaceRoot.Instance, cancellationToken))
        {
        }
    }
}
