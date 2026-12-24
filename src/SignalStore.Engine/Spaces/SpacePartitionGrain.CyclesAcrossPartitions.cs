using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Spaces.Computed.Helpers;
using SignalStore.Engine.Spaces.Cycles.Helpers;
using SignalStore.Engine.Spaces.Model.Helpers;

namespace SignalStore.Engine.Spaces;

public abstract partial class SpacePartitionGrain
{
    public ValueTask<UpstreamOfThePaths> WalkUpstreamOf(IReadOnlyList<VariablePath> paths)
    {
        RejectPathsOwnedByAnotherPartition(paths);
        return ValueTask.FromResult(UpstreamWalkHelpers.WalkUpstreamHere(paths, DependenciesHeldHere, OwnsThePath, []));
    }

    async ValueTask RejectCyclesAcrossTheGrainsOfTheSpace(AddVariablesPlan plan)
    {
        if (OwnsEveryPath)
        {
            return;
        }

        var dependenciesAfterTheBatch = plan.DependenciesAfterTheBatch(_space);
        foreach (var computed in plan.ComputedToAddOrReplace())
        {
            await RejectACycleAcrossTheGrainsThrough(computed.Path, dependenciesAfterTheBatch);
        }
    }

    async ValueTask RejectACycleAcrossTheGrainsThrough(VariablePath computedPath, Func<VariablePath, IReadOnlyList<VariablePath>> dependenciesAfterTheBatch)
    {
        var visitedPaths = new HashSet<VariablePath>();
        IReadOnlyList<VariablePath> pathsToWalk = dependenciesAfterTheBatch(computedPath);
        while (pathsToWalk.Count > 0)
        {
            var walkedHere = UpstreamWalkHelpers.WalkUpstreamHere(pathsToWalk, dependenciesAfterTheBatch, OwnsThePath, visitedPaths);
            RejectAWalkThatReachesTheComputed(computedPath, walkedHere);
            pathsToWalk = walkedHere.PathsHeldElsewhere.Count == 0 ? [] : await WalkUpstreamInTheGrainsHolding(walkedHere.PathsHeldElsewhere, visitedPaths);
        }
    }

    async ValueTask<IReadOnlyList<VariablePath>> WalkUpstreamInTheGrainsHolding(IReadOnlyList<VariablePath> paths, HashSet<VariablePath> visitedPaths)
    {
        var walkedByEachOwner = await _topology.Directory.CallTheOwnersOf(SpaceId, paths, static path => path, static (owner, ownedPaths) => owner.WalkUpstreamOf(ownedPaths));
        foreach (var walked in walkedByEachOwner)
        {
            visitedPaths.UnionWith(walked.Result.VisitedPaths);
        }

        return [.. walkedByEachOwner.SelectMany(static walked => walked.Result.PathsHeldElsewhere).Where(path => !visitedPaths.Contains(path)).Distinct()];
    }

    IReadOnlyList<VariablePath> DependenciesHeldHere(VariablePath path) => _space.FindVariable(path)?.Kind.DependsOn ?? [];

    static void RejectAWalkThatReachesTheComputed(VariablePath computedPath, UpstreamOfThePaths walked)
    {
        if (walked.VisitedPaths.Contains(computedPath))
        {
            throw new SignalStoreValidationException($"'{computedPath}''s dependencies contain a cycle through other grains of the space.");
        }
    }
}
