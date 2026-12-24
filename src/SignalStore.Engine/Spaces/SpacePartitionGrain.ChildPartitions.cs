using Microsoft.Extensions.Logging;
using R3;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Persistence.Helpers;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Contracts.Tree.Helpers;
using SignalStore.Engine.Spaces.Partitions.Dtos;
using SignalStore.Engine.Spaces.Partitions.Helpers;
using SignalStore.Engine.Spaces.Tree.Helpers;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces;

public abstract partial class SpacePartitionGrain
{
    const int MaximumChildPartitionsCalledTogether = 50;

    readonly OperationsOneAfterAnother _changesOfTheChildPartitions = new();
    readonly Subject<IReadOnlyList<VariablePath>> _namespacesMovedToTheirOwnGrain = new();

    public async ValueTask CreateTheMissingNamespaces(IReadOnlyList<VariablePath> paths)
    {
        RejectPathsOwnedByAnotherPartition(paths);
        var missingPaths = paths.Where(path => !_space.IsANamespace(path)).ToList();
        if (missingPaths.Count > 0)
        {
            await SetNamespaces([.. missingPaths.Select(static path => new NewNamespace(path, null))]);
        }

        await EstablishTheGrainsThatAreMissingAt(paths);
    }

    public async ValueTask MoveNamespaceToItsOwnGrain(VariablePath namespacePath)
    {
        await CompleteOrCancelTheMovesInProgress();
        RejectAPathOwnedByAnotherPartition(namespacePath);
        _space.RejectPathsThatAreNotNamespaces([namespacePath]);
        if (ChildPartitions.AlreadyRunsOnItsOwnGrain(namespacePath))
        {
            return;
        }

        _space.RejectANamespaceThatHoldsSomething(namespacePath);
        await SaveTheChildPartitions(ChildPartitions.WithTheNamespaceMovingToItsOwnGrain(namespacePath, ValuesPersistence.InUse));
        await RegisterAndEstablishTheGrainsOfTheChildPartitions([namespacePath]);
    }

    public async ValueTask BringNamespaceBackToItsParentGrain(VariablePath namespacePath)
    {
        await CompleteOrCancelTheMovesInProgress();
        ChildPartitions.RejectANamespaceThatWasNotMovedToItsOwnGrain(namespacePath);
        await ChildPartitionAt(namespacePath).ReleaseFromItsParent();
        await SaveTheChildPartitions(ChildPartitions.WithoutTheNamespace(namespacePath));
        await UnregisterThePartitionsLoggingAFailure([namespacePath]);
    }

    public async ValueTask LetEveryChildOfTheNamespaceRunOnItsOwnGrain(VariablePath namespacePath)
    {
        RejectChildrenOwnedByAnotherPartition(new TheNamespaceAt(namespacePath));
        if (ChildPartitions.NamespacesWhoseEveryChildRunsOnItsOwnGrain.Contains(namespacePath))
        {
            return;
        }

        _space.RejectPathsThatAreNotNamespaces([namespacePath]);
        _space.RejectANamespaceThatAlreadyHasChildren(namespacePath);
        await SaveTheChildPartitions(ChildPartitions.WithEveryChildOfTheNamespaceOnItsOwnGrain(namespacePath));
    }

    public ValueTask<ChildPartitionRouting> GetChildPartitionRouting() => ValueTask.FromResult(ChildPartitionRouting);

    protected ChildPartitionsOfThePartition ChildPartitions => _savedSpace.State.ChildPartitions;

    protected async ValueTask AdoptTheNamespacesDefinedByTheParent(IReadOnlyList<NamespaceDefinition> namespaceAndItsAncestors)
    {
        AddOrReplaceEachNamespaceWithItsAncestors(namespaceAndItsAncestors);
        await _savedSpaceWriter.SaveTheSpaceNow();
    }

    protected async ValueTask CompleteOrCancelTheMovesInProgress()
    {
        if (ChildPartitions.NamespacesMovingToTheirOwnGrain.Any())
        {
            await _changesOfTheChildPartitions.Run(CompleteOrCancelEveryMove);
        }
    }

    async Task CompleteOrCancelEveryMove()
    {
        foreach (var namespacePath in ChildPartitions.NamespacesMovingToTheirOwnGrain.Where(path => !ChildPartitions.RunsOnItsOwnGrainBecauseItsParentAsksForIt(path)).ToList())
        {
            if (await ChildPartitionAt(namespacePath).IsEstablishedByItsParent())
            {
                await SaveTheChildPartitionsOnTheirOwnGrainAndTellThemWhatTheyMissed(ChildPartitions.WithTheNamespaceOnItsOwnGrainToldEverythingAgain(namespacePath));
            }
            else
            {
                await CancelTheMove(namespacePath);
            }
        }

        await RegisterAndEstablishTheGrainsOfTheChildPartitions([.. ChildPartitions.NamespacesMovingToTheirOwnGrain]);
    }

    async ValueTask AddTheNamespacesThenEstablishTheGrainsOfTheChildrenThatRunOnTheirOwn(IReadOnlyList<NamespaceDefinition> definitions, ValuesPersistenceChoice persistenceOfTheNewGrains)
    {
        var paths = definitions.Select(static definition => definition.Path).ToList();
        RecordTheNewChildPartitionsAsMovingWithoutSaving(paths.Where(IsANewNamespaceThatRunsOnItsOwnGrain).ToList(), persistenceOfTheNewGrains);
        AddOrReplaceEachNamespaceWithItsAncestors(definitions);
        if (!paths.Any(IsMissingItsOwnGrain))
        {
            await SaveTheNewNamespaces();
            return;
        }

        await _changesOfTheChildPartitions.Run(async () =>
        {
            await SaveTheNewNamespaces();
            await RegisterAndEstablishTheGrainsOfTheChildPartitions(paths.Where(IsMissingItsOwnGrain).ToList());
        });
    }

    async ValueTask SaveTheNewNamespaces()
    {
        await SaveTheSpaceThenItsVariableIndex();
        _topology.Directory.ForgetTheRoutingOfThePartition(IdentifyThisPartition());
    }

    async ValueTask EstablishTheGrainsThatAreMissingAt(IReadOnlyList<VariablePath> namespacePaths)
    {
        if (namespacePaths.Any(IsMissingItsOwnGrain))
        {
            await _changesOfTheChildPartitions.Run(async () => await RegisterAndEstablishTheGrainsOfTheChildPartitions(namespacePaths.Where(IsMissingItsOwnGrain).ToList()));
        }
    }

    void RecordTheNewChildPartitionsAsMovingWithoutSaving(IReadOnlyList<VariablePath> newChildPartitions, ValuesPersistenceChoice persistence) =>
        _savedSpace.State = _savedSpace.State with { ChildPartitions = newChildPartitions.Aggregate(ChildPartitions, (childPartitions, path) => childPartitions.WithTheNamespaceMovingToItsOwnGrain(path, persistence.ResolveForTheNamespace(path, ValuesPersistence.InUse))) };

    bool IsANewNamespaceThatRunsOnItsOwnGrain(VariablePath namespacePath) =>
        !_space.IsANamespace(namespacePath) && ChildPartitions.RunsOnItsOwnGrainBecauseItsParentAsksForIt(namespacePath);

    bool IsMissingItsOwnGrain(VariablePath namespacePath) =>
        ChildPartitions.IsMovingToItsOwnGrain(namespacePath) && ChildPartitions.RunsOnItsOwnGrainBecauseItsParentAsksForIt(namespacePath);

    async ValueTask RegisterAndEstablishTheGrainsOfTheChildPartitions(IReadOnlyList<VariablePath> namespacePaths)
    {
        if (namespacePaths.Count == 0)
        {
            return;
        }

        var functions = _functions.FunctionsAtTheirVersion;
        var persistenceByNamespace = namespacePaths.ToDictionary(static path => path, path => ChildPartitions.ByNamespacePath[path].PersistenceToAdopt);
        await _topology.Registry.RegisterPartitions(SpaceId, namespacePaths, CancellationToken.None);
        var establishedPaths = new List<VariablePath>(namespacePaths.Count);
        try
        {
            await CallAFewTogether(namespacePaths, async path =>
            {
                await ChildPartitionAt(path).EstablishAsTheGrainOfItsNamespace(DefinitionsOfTheNamespaceAndItsAncestors(path), functions, persistenceByNamespace[path]);
                establishedPaths.Add(path);
            });
        }
        finally
        {
            await SaveTheChildPartitionsOnTheirOwnGrainAndTellThemWhatTheyMissed(establishedPaths.Aggregate(ChildPartitions, (childPartitions, path) =>
                childPartitions.WithTheNamespaceOnItsOwnGrain(path, functions.Version, persistenceByNamespace[path].Version)));
        }
    }

    static async ValueTask<IReadOnlyList<TAnswer>> AskAFewTogether<TAnswer>(IEnumerable<VariablePath> childPartitions, Func<VariablePath, ValueTask<TAnswer>> askOne)
    {
        var answers = new List<TAnswer>();
        foreach (var askedTogether in childPartitions.Chunk(MaximumChildPartitionsCalledTogether))
        {
            answers.AddRange(await Task.WhenAll(askedTogether.Select(path => askOne(path).AsTask())));
        }

        return answers;
    }

    static async ValueTask CallAFewTogether(IReadOnlyList<VariablePath> childPartitions, Func<VariablePath, ValueTask> callOne)
    {
        foreach (var calledTogether in childPartitions.Chunk(MaximumChildPartitionsCalledTogether))
        {
            await Task.WhenAll(calledTogether.Select(path => callOne(path).AsTask()));
        }
    }

    async ValueTask CancelTheMove(VariablePath namespacePath)
    {
        await ChildPartitionAt(namespacePath).ReleaseFromItsParent();
        await UnregisterThePartitionsLoggingAFailure([namespacePath]);
        await SaveTheChildPartitions(ChildPartitions.WithoutTheNamespace(namespacePath));
    }

    async ValueTask SaveTheChildPartitionsOnTheirOwnGrainAndTellThemWhatTheyMissed(ChildPartitionsOfThePartition childPartitions)
    {
        await SaveTheChildPartitions(childPartitions);
        await TellTheChildPartitionsBehindTheFunctions();
        await TellTheChildPartitionsBehindTheValuesPersistence();
    }

    async ValueTask SaveTheChildPartitions(ChildPartitionsOfThePartition childPartitions)
    {
        var childPartitionsBefore = ChildPartitions.ByNamespacePath;
        await _savedSpaceWriter.ReplaceAPartOfTheSavedSpaceAndSaveIt(static state => state.ChildPartitions, static (state, part) => state with { ChildPartitions = part }, childPartitions);
        _topology.Directory.ForgetTheRoutingOfThePartition(IdentifyThisPartition());
        var namespacesWithAnotherGrain = ChildPartitions.ByNamespacePath.NamespacesWhoseGrainDiffersFrom(childPartitionsBefore).ToList();
        TellWhoFollowsTheTreeAroundTheNamespaces(namespacesWithAnotherGrain);
        TellTheValueStreamsWhichNamespacesMoved([.. namespacesWithAnotherGrain.Where(ChildPartitions.IsOnItsOwnGrain)]);
        await TellTheWatchersOfTheExistenceAboutTheNewOwnersOfThePaths();
    }

    void TellTheValueStreamsWhichNamespacesMoved(IReadOnlyList<VariablePath> movedToTheirOwnGrain)
    {
        if (movedToTheirOwnGrain.Count > 0)
        {
            _namespacesMovedToTheirOwnGrain.OnNext(movedToTheirOwnGrain);
        }
    }

    void TellWhoFollowsTheTreeAroundTheNamespaces(IEnumerable<VariablePath> namespacePaths)
    {
        foreach (var node in namespacePaths.SelectMany(static path => new TreeParent[] { path.TreeParent, new TheNamespaceAt(path) }).Distinct())
        {
            _space.TellThatTheChildrenChanged(node);
        }
    }

    async ValueTask UnregisterThePartitionsLoggingAFailure(IReadOnlyList<VariablePath> namespacePaths)
    {
        try
        {
            await _topology.Registry.UnregisterPartitions(SpaceId, namespacePaths, CancellationToken.None);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "The registry still lists {NamespacePaths} of space {SpaceId}, which no longer run on their own grain.", namespacePaths, SpaceId);
        }
    }

    List<NamespaceDefinition> DefinitionsOfTheNamespaceAndItsAncestors(VariablePath namespacePath) =>
        [.. namespacePath.Ancestors.Reverse().Append(namespacePath).Select(path => _space.NamespacesByPath[path])];

    ISpaceNamespaceGrain ChildPartitionAt(VariablePath namespacePath) =>
        GrainFactory.GetNamespacePartition(new TheNamespacePartition(SpaceId, namespacePath));

    ChildPartitionRouting ChildPartitionRouting => _childPartitionRouting.RoutingOf(ChildPartitions);

    Guid SpaceId => PartitionIdentity.SpaceId;
}
