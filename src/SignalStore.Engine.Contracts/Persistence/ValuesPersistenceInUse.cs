using SignalStore.Engine.Contracts.Tree;

namespace SignalStore.Engine.Contracts.Persistence;

[GenerateSerializer]
public sealed record ValuesPersistenceInUse(
    [property: Id(0)] ValuesPersistencePolicy Policy,
    [property: Id(1)] TreeParent ChosenBy)
{
    public static ValuesPersistenceInUse DefaultOfASpace { get; } = new(PersistValuesEveryInterval.Default, TheSpaceRoot.Instance);
}
