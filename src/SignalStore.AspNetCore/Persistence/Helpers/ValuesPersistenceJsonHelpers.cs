using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.HttpContracts.Persistence.Dtos;

namespace SignalStore.AspNetCore.Persistence.Helpers;

public static class ValuesPersistenceJsonHelpers
{
    public static ValuesPersistencePolicy ToPolicy(this ValuesPersistencePolicyJson json) => json switch
    {
        OnEveryChangeJson => PersistValuesOnEveryChange.Instance,
        EveryIntervalJson every => PersistValuesEveryInterval.Create(every.Interval),
        OnlyOnDeactivationJson => PersistValuesOnlyOnDeactivation.Instance,
        _ => throw new ArgumentOutOfRangeException(nameof(json))
    };

    public static ValuesPersistenceChoice ToChoice(this NamespaceValuesPersistenceJson json) =>
        json.Policy is { } policy ? new ChosenValuesPersistence(policy.ToPolicy()) : InheritedValuesPersistence.Instance;

    public static ValuesPersistenceInUseJson ToJson(this ValuesPersistenceInUse persistence) =>
        new(persistence.Policy.ToJson(), (persistence.ChosenBy.Value as TheNamespaceAt)?.Path);

    static ValuesPersistencePolicyJson ToJson(this ValuesPersistencePolicy policy) => policy.Value switch
    {
        PersistValuesOnEveryChange => new OnEveryChangeJson(),
        PersistValuesEveryInterval every => new EveryIntervalJson(every.Interval),
        PersistValuesOnlyOnDeactivation => new OnlyOnDeactivationJson(),
        _ => throw new ArgumentOutOfRangeException(nameof(policy))
    };
}
