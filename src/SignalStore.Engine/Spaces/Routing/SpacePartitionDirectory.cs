using System.Collections.Concurrent;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tree;

namespace SignalStore.Engine.Spaces.Routing;

public sealed class SpacePartitionDirectory(IGrainFactory grains)
{
    const string RootPartitionKey = "";
    const int MaximumPartitionsAskedTogether = 50;

    readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, RoutedPartition>> _partitionsBySpace = new();

    public async ValueTask<SpacePartitionIdentity> FindThePartitionOwning(Guid spaceId, VariablePath path) => (await FindTheOwnerOf(spaceId, path)).Identity;

    public async ValueTask<SpacePartitionIdentity> FindThePartitionOwningTheChildrenOf(Guid spaceId, TreeParent parent) =>
        (await FindTheOwnerOfTheChildrenOf(spaceId, parent)).Identity;

    public void ForgetTheRoutingOf(Guid spaceId) => _partitionsBySpace.TryRemove(spaceId, out _);

    public void ForgetTheRoutingOfThePartition(SpacePartitionIdentity identity)
    {
        if (_partitionsBySpace.TryGetValue(identity.SpaceId, out var partitions))
        {
            partitions.TryRemove(KeyOf(identity), out _);
        }
    }

    public ValueTask<TResult> CallThePartitionOwning<TResult>(Guid spaceId, VariablePath path, Func<ISpacePartition, ValueTask<TResult>> call) =>
        CallTheOwnerRetryingOnceOnAStaleRoute(spaceId, () => FindTheOwnerOf(spaceId, path), call);

    public ValueTask<TResult> CallThePartitionOwningTheChildrenOf<TResult>(Guid spaceId, TreeParent parent, Func<ISpacePartition, ValueTask<TResult>> call) =>
        CallTheOwnerRetryingOnceOnAStaleRoute(spaceId, () => FindTheOwnerOfTheChildrenOf(spaceId, parent), call);

    public async ValueTask CallThePartitionOwningTheChildrenOf(Guid spaceId, TreeParent parent, Func<ISpacePartition, ValueTask> call) =>
        await CallThePartitionOwningTheChildrenOf(spaceId, parent, async partition =>
        {
            await call(partition);
            return true;
        });

    public async ValueTask CallThePartitionOwning(Guid spaceId, VariablePath path, Func<ISpacePartition, ValueTask> call) =>
        await CallThePartitionOwning(spaceId, path, async partition =>
        {
            await call(partition);
            return true;
        });

    public async ValueTask CallThePartitionOwningAfterCreatingTheNamespacesItLacks(Guid spaceId, VariablePath path, Func<VariablePath, ValueTask> createTheNamespace, Func<ISpacePartition, ValueTask> call)
    {
        var owner = await FindTheOwnerOf(spaceId, path);
        try
        {
            await call(owner.Grain);
        }
        catch (PathOwnedByAnotherPartitionException)
        {
            ForgetTheRoutingOnTheWayTo(owner);
            foreach (var namespacePath in await FindTheNamespacesOnTheirOwnGrainThatTheirParentAsksFor(spaceId, [path]))
            {
                await createTheNamespace(namespacePath);
            }

            await CallThePartitionOwning(spaceId, path, call);
        }
    }

    public ValueTask<IReadOnlyList<PartitionBatchResult<TResult>>> CallTheOwnersOf<TItem, TResult>(Guid spaceId, IReadOnlyList<TItem> items, Func<TItem, VariablePath> pathOf, Func<ISpacePartition, IReadOnlyList<TItem>, ValueTask<TResult>> callOneOwner) =>
        CallTheOwnersOf(spaceId, items, pathOf, callOneOwner, TheCallIsRejected.Instance);

    public async ValueTask<IReadOnlyList<PartitionBatchResult<TResult>>> CallTheOwnersOf<TItem, TResult>(Guid spaceId, IReadOnlyList<TItem> items, Func<TItem, VariablePath> pathOf, Func<ISpacePartition, IReadOnlyList<TItem>, ValueTask<TResult>> callOneOwner, WhenANamespaceIsMissing<TItem, TResult> whenANamespaceIsMissing)
    {
        if (items.Count == 0)
        {
            return [];
        }

        var batches = await SplitTheRequestByOwner(spaceId, [.. Enumerable.Range(0, items.Count)], index => pathOf(items[index]));
        var answers = await Task.WhenAll(batches.Select(batch => CallOneOwnerNotingAStaleRoute(batch, items, callOneOwner).AsTask()));
        var results = answers.Select(static answer => answer.Value).OfType<PartitionBatchResult<TResult>>().ToList();
        var staleBatches = answers.Select(static answer => answer.Value).OfType<TheRouteIsStale>().Select(static stale => stale.Batch).ToList();
        return staleBatches.Count == 0
            ? results
            : [.. results, .. await CallTheFreshOwnersOf(spaceId, staleBatches, items, pathOf, callOneOwner, whenANamespaceIsMissing)];
    }

    public ValueTask CallTheOwnersOf<TItem>(Guid spaceId, IReadOnlyList<TItem> items, Func<TItem, VariablePath> pathOf, Func<ISpacePartition, IReadOnlyList<TItem>, ValueTask> callOneOwner) =>
        CallTheOwnersOf(spaceId, items, pathOf, callOneOwner, TheCallIsRejected.Instance);

    public async ValueTask CallTheOwnersOf<TItem>(Guid spaceId, IReadOnlyList<TItem> items, Func<TItem, VariablePath> pathOf, Func<ISpacePartition, IReadOnlyList<TItem>, ValueTask> callOneOwner, WhenANamespaceIsMissing<TItem, bool> whenANamespaceIsMissing) =>
        await CallTheOwnersOf(spaceId, items, pathOf, async (owner, batch) =>
        {
            await callOneOwner(owner, batch);
            return true;
        }, whenANamespaceIsMissing);

    async ValueTask<TResult> CallTheOwnerRetryingOnceOnAStaleRoute<TResult>(Guid spaceId, Func<ValueTask<RoutedPartition>> findTheOwner, Func<ISpacePartition, ValueTask<TResult>> call)
    {
        var owner = await findTheOwner();
        try
        {
            return await call(owner.Grain);
        }
        catch (PathOwnedByAnotherPartitionException)
        {
            ForgetTheRoutingOnTheWayTo(owner);
            return await CallAFreshOwner(spaceId, await findTheOwner(), call);
        }
    }

    async ValueTask<TResult> CallAFreshOwner<TResult>(Guid spaceId, RoutedPartition owner, Func<ISpacePartition, ValueTask<TResult>> call)
    {
        try
        {
            return await call(owner.Grain);
        }
        catch (NamespaceNotOnItsOwnGrainException)
        {
            await RejectANamespaceThatDoesNotExist(spaceId, owner.Identity);
            throw;
        }
    }

    async ValueTask<AnswerOfAnOwner<TResult>> CallOneOwnerNotingAStaleRoute<TItem, TResult>(OwnerBatch batch, IReadOnlyList<TItem> items, Func<ISpacePartition, IReadOnlyList<TItem>, ValueTask<TResult>> callOneOwner)
    {
        try
        {
            return await CallOneOwner(batch, items, callOneOwner);
        }
        catch (PathOwnedByAnotherPartitionException)
        {
            return new TheRouteIsStale(batch);
        }
    }

    async ValueTask<IReadOnlyList<PartitionBatchResult<TResult>>> CallTheFreshOwnersOf<TItem, TResult>(Guid spaceId, IReadOnlyList<OwnerBatch> staleBatches, IReadOnlyList<TItem> items, Func<TItem, VariablePath> pathOf, Func<ISpacePartition, IReadOnlyList<TItem>, ValueTask<TResult>> callOneOwner, WhenANamespaceIsMissing<TItem, TResult> whenANamespaceIsMissing)
    {
        foreach (var batch in staleBatches)
        {
            ForgetTheRoutingOnTheWayTo(batch.Owner);
        }

        var requestIndexes = staleBatches.SelectMany(static batch => batch.RequestIndexes).Order().ToList();
        if (whenANamespaceIsMissing.Value is TheNamespaceIsCreatedFirst)
        {
            await CreateTheMissingNamespacesAbove(spaceId, [.. requestIndexes.Select(index => pathOf(items[index])).Distinct()]);
        }

        var freshBatches = await SplitTheRequestByOwner(spaceId, requestIndexes, index => pathOf(items[index]));
        return await Task.WhenAll(freshBatches.Select(batch => CallOneFreshOwner(spaceId, batch, items, callOneOwner, whenANamespaceIsMissing).AsTask()));
    }

    async ValueTask CreateTheMissingNamespacesAbove(Guid spaceId, IReadOnlyList<VariablePath> paths)
    {
        var namespacePaths = await FindTheNamespacesOnTheirOwnGrainThatTheirParentAsksFor(spaceId, paths);
        await CallTheOwnersOf(spaceId, namespacePaths, static path => path, static (parent, children) => parent.CreateTheMissingNamespaces(children));
    }

    async ValueTask<IReadOnlyList<VariablePath>> FindTheNamespacesOnTheirOwnGrainThatTheirParentAsksFor(Guid spaceId, IReadOnlyList<VariablePath> paths)
    {
        await AskTogetherForTheRoutingOnTheWayTo(spaceId, paths);
        var namespacePaths = new HashSet<VariablePath>();
        foreach (var path in paths)
        {
            var partition = await RootPartitionOf(spaceId);
            while (partition.ChildRouting.PartitionRootHolding(path) is { } childPartitionRoot)
            {
                if (partition.ChildRouting.RunsOnItsOwnGrainBecauseItsParentAsksForIt(childPartitionRoot))
                {
                    namespacePaths.Add(childPartitionRoot);
                }

                partition = await NamespacePartitionOf(spaceId, childPartitionRoot);
            }
        }

        return [.. namespacePaths];
    }

    async ValueTask<PartitionBatchResult<TResult>> CallOneFreshOwner<TItem, TResult>(Guid spaceId, OwnerBatch batch, IReadOnlyList<TItem> items, Func<ISpacePartition, IReadOnlyList<TItem>, ValueTask<TResult>> callOneOwner, WhenANamespaceIsMissing<TItem, TResult> whenANamespaceIsMissing)
    {
        try
        {
            return await CallOneOwner(batch, items, callOneOwner);
        }
        catch (NamespaceNotOnItsOwnGrainException) when (whenANamespaceIsMissing.Value is TheMissingItemsAreAnswered<TItem, TResult>)
        {
            var missing = (TheMissingItemsAreAnswered<TItem, TResult>)whenANamespaceIsMissing.Value;
            return new PartitionBatchResult<TResult>(batch.RequestIndexes, missing.Answer(batch.ItemsOf(items)));
        }
        catch (NamespaceNotOnItsOwnGrainException)
        {
            await RejectANamespaceThatDoesNotExist(spaceId, batch.Owner.Identity);
            throw;
        }
    }

    async ValueTask RejectANamespaceThatDoesNotExist(Guid spaceId, SpacePartitionIdentity identity)
    {
        if (!await TheNamespaceExists(spaceId, identity))
        {
            throw new SignalStoreValidationException($"The namespace '{PathOfTheNamespace(identity)}' does not exist: create it first, or add a variable to it, which creates it too.");
        }
    }

    ValueTask<bool> TheNamespaceExists(Guid spaceId, SpacePartitionIdentity identity) =>
        CallThePartitionOwning(spaceId, PathOfTheNamespace(identity), owner => owner.HoldsAVariableOrANamespaceAt(PathOfTheNamespace(identity)));

    async ValueTask<PartitionBatchResult<TResult>> CallOneOwner<TItem, TResult>(OwnerBatch batch, IReadOnlyList<TItem> items, Func<ISpacePartition, IReadOnlyList<TItem>, ValueTask<TResult>> callOneOwner) =>
        new(batch.RequestIndexes, await callOneOwner(batch.Owner.Grain, batch.ItemsOf(items)));

    async ValueTask<IReadOnlyList<OwnerBatch>> SplitTheRequestByOwner(Guid spaceId, IReadOnlyList<int> requestIndexes, Func<int, VariablePath> pathAt)
    {
        var root = await RootPartitionOf(spaceId);
        return root.ChildRouting.HasNoChildPartition
            ? [new OwnerBatch(root, requestIndexes)]
            : await SplitTheRequestAmongTheRootAndItsChildPartitions(spaceId, requestIndexes, pathAt);
    }

    async ValueTask<IReadOnlyList<OwnerBatch>> SplitTheRequestAmongTheRootAndItsChildPartitions(Guid spaceId, IReadOnlyList<int> requestIndexes, Func<int, VariablePath> pathAt)
    {
        var ownerByPath = new Dictionary<VariablePath, RoutedPartition>(requestIndexes.Count);
        var askedForEveryRouting = false;
        var requestIndexesByOwner = new OrderedDictionary<SpacePartitionIdentity, (RoutedPartition Owner, List<int> RequestIndexes)>();
        foreach (var requestIndex in requestIndexes)
        {
            var path = pathAt(requestIndex);
            if (!ownerByPath.TryGetValue(path, out var owner))
            {
                var search = FindTheOwnerOf(spaceId, path);
                if (!search.IsCompleted && !askedForEveryRouting)
                {
                    askedForEveryRouting = true;
                    await AskTogetherForTheRoutingOnTheWayTo(spaceId, [.. requestIndexes.Select(pathAt).Distinct()]);
                }

                owner = await search;
                ownerByPath.Add(path, owner);
            }

            if (!requestIndexesByOwner.TryGetValue(owner.Identity, out var owned))
            {
                requestIndexesByOwner.Add(owner.Identity, owned = (owner, []));
            }

            owned.RequestIndexes.Add(requestIndex);
        }

        return [.. requestIndexesByOwner.Values.Select(static owned => new OwnerBatch(owned.Owner, owned.RequestIndexes))];
    }

    async ValueTask AskTogetherForTheRoutingOnTheWayTo(Guid spaceId, IReadOnlyList<VariablePath> paths)
    {
        await RootPartitionOf(spaceId);
        while (PartitionsWithAnUnknownRoutingOnTheWayTo(spaceId, paths) is { Count: > 0 } unknownPartitions)
        {
            foreach (var askedTogether in unknownPartitions.Chunk(MaximumPartitionsAskedTogether))
            {
                await Task.WhenAll(askedTogether.Select(namespacePath => NamespacePartitionOf(spaceId, namespacePath).AsTask()));
            }
        }
    }

    HashSet<VariablePath> PartitionsWithAnUnknownRoutingOnTheWayTo(Guid spaceId, IReadOnlyList<VariablePath> paths) =>
        [.. paths.Select(path => FirstPartitionWithAnUnknownRoutingOnTheWayTo(spaceId, path)).OfType<VariablePath>()];

    VariablePath? FirstPartitionWithAnUnknownRoutingOnTheWayTo(Guid spaceId, VariablePath path)
    {
        var partition = KnownPartitionOrNull(spaceId, RootPartitionKey);
        while (partition?.ChildRouting.PartitionRootHolding(path) is { } childPartitionRoot)
        {
            partition = KnownPartitionOrNull(spaceId, childPartitionRoot.Text);
            if (partition is null)
            {
                return childPartitionRoot;
            }
        }

        return null;
    }

    async ValueTask<RoutedPartition> FindTheOwnerOf(Guid spaceId, VariablePath path)
    {
        var partition = await RootPartitionOf(spaceId);
        while (partition.ChildRouting.PartitionRootHolding(path) is { } childPartitionRoot)
        {
            partition = await NamespacePartitionOf(spaceId, childPartitionRoot);
        }

        return partition;
    }

    async ValueTask<RoutedPartition> FindTheOwnerOfTheChildrenOf(Guid spaceId, TreeParent parent)
    {
        var partition = await RootPartitionOf(spaceId);
        if (parent.Value is not TheNamespaceAt namespaceAt)
        {
            return partition;
        }

        while (partition.ChildRouting.PartitionRootHoldingTheChildrenOf(namespaceAt.Path) is { } childPartitionRoot)
        {
            partition = await NamespacePartitionOf(spaceId, childPartitionRoot);
        }

        return partition;
    }

    ValueTask<RoutedPartition> RootPartitionOf(Guid spaceId) =>
        KnownPartitionOrNull(spaceId, RootPartitionKey) is { } root
            ? ValueTask.FromResult(root)
            : AskThePartitionForItsRouting(spaceId, RootPartitionKey, new TheRootPartition(spaceId));

    ValueTask<RoutedPartition> NamespacePartitionOf(Guid spaceId, VariablePath namespacePath) =>
        KnownPartitionOrNull(spaceId, namespacePath.Text) is { } partition
            ? ValueTask.FromResult(partition)
            : AskThePartitionForItsRouting(spaceId, namespacePath.Text, new TheNamespacePartition(spaceId, namespacePath));

    void ForgetTheRoutingOnTheWayTo(RoutedPartition owner)
    {
        if (!_partitionsBySpace.TryGetValue(owner.Identity.SpaceId, out var partitions))
        {
            return;
        }

        partitions.TryRemove(RootPartitionKey, out _);
        if (owner.Identity.Value is TheNamespacePartition { Path: var namespacePath })
        {
            partitions.TryRemove(namespacePath.Text, out _);
            foreach (var ancestor in namespacePath.Ancestors)
            {
                partitions.TryRemove(ancestor.Text, out _);
            }
        }
    }

    static string KeyOf(SpacePartitionIdentity identity) => identity.Value is TheNamespacePartition { Path: var namespacePath } ? namespacePath.Text : RootPartitionKey;

    static VariablePath PathOfTheNamespace(SpacePartitionIdentity identity) => ((TheNamespacePartition)identity.Value!).Path;

    RoutedPartition? KnownPartitionOrNull(Guid spaceId, string partitionKey) =>
        _partitionsBySpace.TryGetValue(spaceId, out var partitions) ? partitions.GetValueOrDefault(partitionKey) : null;

    async ValueTask<RoutedPartition> AskThePartitionForItsRouting(Guid spaceId, string partitionKey, SpacePartitionIdentity identity)
    {
        var partitions = _partitionsBySpace.GetOrAdd(spaceId, static _ => new ConcurrentDictionary<string, RoutedPartition>());
        var grain = grains.GetPartition(identity);
        var partition = new RoutedPartition(identity, grain, await grain.GetChildPartitionRouting());
        partitions[partitionKey] = partition;
        return partition;
    }

    sealed record RoutedPartition(SpacePartitionIdentity Identity, ISpacePartition Grain, ChildPartitionRouting ChildRouting);

    union AnswerOfAnOwner<TResult>(PartitionBatchResult<TResult>, TheRouteIsStale);

    sealed record TheRouteIsStale(OwnerBatch Batch);

    sealed record OwnerBatch(RoutedPartition Owner, IReadOnlyList<int> RequestIndexes)
    {
        public IReadOnlyList<TItem> ItemsOf<TItem>(IReadOnlyList<TItem> requestedItems) =>
            RequestIndexes.Count == requestedItems.Count ? requestedItems : [.. RequestIndexes.Select(index => requestedItems[index])];
    }
}
