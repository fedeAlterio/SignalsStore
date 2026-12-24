using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Contracts.Persistence.Helpers;

public static class ValuesPersistencePolicyHelpers
{
    public static ValuesPersistencePolicy RejectInvalidPolicy(this ValuesPersistencePolicy policy) => policy.Value switch
    {
        PersistValuesOnEveryChange or PersistValuesOnlyOnDeactivation => policy,
        PersistValuesEveryInterval everyInterval => PersistValuesEveryInterval.Create(everyInterval.Interval),
        _ => throw new SignalStoreValidationException("A values persistence policy must say when values are saved.")
    };
}
