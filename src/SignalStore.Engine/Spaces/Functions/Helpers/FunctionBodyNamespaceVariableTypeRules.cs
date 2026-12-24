using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Validation.Helpers;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Values.Helpers;
using SignalsDotnet;

namespace SignalStore.Engine.Spaces.Functions.Helpers;

public static class FunctionBodyNamespaceVariableTypeRules
{
    public static void RejectNamespaceVariablesOfAnotherType(FunctionName function, IReadOnlyList<VariableValueType> declaredTypes, IReadOnlyList<VariablePath> namespaceVariablePaths, Func<VariablePath, VariableValueType> typeOf)
    {
        using (Signal.UntrackedScope())
        {
            for (var index = 0; index < declaredTypes.Count; index++)
            {
                var actualType = typeOf(namespaceVariablePaths[index]);
                if (!actualType.Equals(declaredTypes[index]))
                {
                    throw new SignalStoreValidationException($"'{namespaceVariablePaths[index]}' is {actualType.Name.WithItsArticle()}, but the function '{function}' declares it as {declaredTypes[index].Name.WithItsArticle()}.");
                }
            }
        }
    }
}
