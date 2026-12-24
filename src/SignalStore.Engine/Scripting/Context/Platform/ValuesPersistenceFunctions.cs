using SignalStore.Engine.Contracts.Persistence;

namespace SignalStore.Engine.Scripting.Context.Platform;

public static class ValuesPersistenceFunctions
{
    public static ValuesPersistenceChoice Inherited() => InheritedValuesPersistence.Instance;

    public static ValuesPersistenceChoice OnEveryChange() => new ChosenValuesPersistence(PersistValuesOnEveryChange.Instance);

    public static ValuesPersistenceChoice EveryInterval(TimeSpan interval) => new ChosenValuesPersistence(PersistValuesEveryInterval.Create(interval));

    public static ValuesPersistenceChoice OnlyOnDeactivation() => new ChosenValuesPersistence(PersistValuesOnlyOnDeactivation.Instance);
}
