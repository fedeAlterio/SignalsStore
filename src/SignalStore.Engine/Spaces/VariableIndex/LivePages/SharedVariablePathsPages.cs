using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using R3Async;
using SignalStore.Engine.Spaces.VariableIndex.Abstractions;
using SignalStore.Engine.Spaces.VariableIndex.Search;
using SignalStore.Engine.Tools.Helpers;

namespace SignalStore.Engine.Spaces.VariableIndex.LivePages;

public sealed class SharedVariablePathsPages
{
    readonly IVariableIndexQueries _index;
    readonly VariableIndexChanges _changes;
    readonly LiveVariablesPageOptions _options;
    readonly TimeProvider _timeProvider;
    readonly ILogger<SharedVariablePathsPages> _logger;
    readonly RefCountTable<FollowedPage, AsyncObservable<VariablePathsPage>> _followedPages;

    public SharedVariablePathsPages(IVariableIndexQueries index, VariableIndexChanges changes, IOptions<LiveVariablesPageOptions> options, TimeProvider timeProvider, ILogger<SharedVariablePathsPages> logger)
    {
        _index = index;
        _changes = changes;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
        _followedPages = RefCountTable.Create<FollowedPage, AsyncObservable<VariablePathsPage>>((page, _) =>
            Task.FromResult(new AsyncDisposableValue<AsyncObservable<VariablePathsPage>>
            {
                Value = PageAtEveryChangeOfTheIndex(page).ShareLatest(ShareConfig.ResetOnCompletionAndRefCountZero),
                Disposable = AsyncDisposable.Empty
            }));
    }

    public AsyncObservable<VariablePathsPage> Follow(Guid spaceId, VariablesPageRequest request) =>
        AsyncObservable.Defer(async cancellationToken =>
        {
            var shared = await _followedPages.GetOrCreateAsync(new FollowedPage(spaceId, request), cancellationToken);
            return shared.Value.OnBackpressureDrop().OnDispose(shared.DisposeAsync);
        });

    AsyncObservable<VariablePathsPage> PageAtEveryChangeOfTheIndex(FollowedPage page)
    {
        AsyncObservable<ChangedVariableIndex>[] reasonsToSearch = [_changes.ChangesOf(page.SpaceId).OnBackpressureDrop(), AsyncObservable.Return<ChangedVariableIndex>(TheIndexOfAnySpace.Instance)];
        return reasonsToSearch
            .Merge()
            .ThrottleFirstLast(_options.ShortestTimeBetweenTwoSearches, _timeProvider)
            .Select(async (_, cancellationToken) => await _index.FindThePage(page.SpaceId, page.Request, cancellationToken))
            .OnErrorResumeAsFailure()
            .Catch(failure => PageAfterAFailedSearch(page, failure));
    }

    AsyncObservable<VariablePathsPage> PageAfterAFailedSearch(FollowedPage page, Exception failure)
    {
        _logger.LogWarning(failure, "A live page of space {SpaceId} could not be searched: it is searched again after {Delay}.", page.SpaceId, _options.DelayBeforeSearchingAgainAfterAFailure);
        Func<AsyncObservable<VariablePathsPage>> searchAgain = () => PageAtEveryChangeOfTheIndex(page);
        return searchAgain.AfterADelayOf(_options.DelayBeforeSearchingAgainAfterAFailure, _timeProvider);
    }

    sealed record FollowedPage(Guid SpaceId, VariablesPageRequest Request);
}
