using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Tree;

namespace SignalStore.Engine.Contracts.Persistence.Helpers;

public static class ValuesPersistenceChoiceHelpers
{
    public static ValuesPersistenceInUse ResolveForTheNamespace(this ValuesPersistenceChoice choice, VariablePath namespacePath, ValuesPersistenceInUse persistenceOfTheParent) => choice.Value switch
    {
        InheritedValuesPersistence => persistenceOfTheParent,
        ChosenValuesPersistence chosen => new ValuesPersistenceInUse(chosen.Policy.RejectInvalidPolicy(), new TheNamespaceAt(namespacePath)),
        _ => throw new SignalStoreValidationException($"The values persistence of '{namespacePath}' must be inherited or chosen.")
    };

    public static bool IsChosenByTheNamespace(this ValuesPersistenceInUse persistence, VariablePath namespacePath) =>
        persistence.ChosenBy.Value is TheNamespaceAt chooser && chooser.Path == namespacePath;
}
