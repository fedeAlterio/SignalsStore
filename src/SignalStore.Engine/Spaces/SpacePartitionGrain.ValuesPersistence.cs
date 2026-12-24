using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Persistence.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Partitions.Helpers;

namespace SignalStore.Engine.Spaces;

public abstract partial class SpacePartitionGrain
{
    public async ValueTask SetValuesPersistenceOfAChildPartition(VariablePath namespacePath, ValuesPersistenceChoice choice)
    {
        RejectAPathOwnedByAnotherPartition(namespacePath);
        ChildPartitions.RejectChoosingThePersistenceOfANamespaceOnTheGrainOfItsParent(namespacePath);
        await SaveTheChildPartitions(ChildPartitions.WithThePersistenceOfTheChildPartition(namespacePath, choice.ResolveForTheNamespace(namespacePath, ValuesPersistence.InUse)));
        await TellTheChildPartitionsBehindTheValuesPersistence();
    }

    public ValueTask<ValuesPersistenceInUse> GetValuesPersistenceOf(TreeParent node)
    {
        RejectChildrenOwnedByAnotherPartition(node);
        return ValueTask.FromResult(ValuesPersistence.InUse);
    }

    protected ValuesPersistenceAtAVersion ValuesPersistence => _savedSpace.State.ValuesPersistence;

    protected async ValueTask AdoptTheValuesPersistenceIfItIsNewer(ValuesPersistenceAtAVersion given)
    {
        if (given.Version.IsNewerThan(ValuesPersistence.Version))
        {
            await UseThePersistenceAndGiveItToTheChildPartitions(given);
        }
    }

    protected async ValueTask UseThePersistenceAndGiveItToTheChildPartitions(ValuesPersistenceAtAVersion persistence)
    {
        var childPartitions = ChildPartitions.WithThePersistenceInheritedByTheChildPartitions(persistence.InUse);
        await _savedSpaceWriter.ReplaceAPartOfTheSavedSpaceAndSaveIt(
            static state => (state.ValuesPersistence, state.ChildPartitions),
            static (state, part) => state with { ValuesPersistence = part.ValuesPersistence, ChildPartitions = part.ChildPartitions },
            (ValuesPersistence: persistence, ChildPartitions: childPartitions));
        await _saveSchedule.StartFollowingANewPolicy();
    }
}
