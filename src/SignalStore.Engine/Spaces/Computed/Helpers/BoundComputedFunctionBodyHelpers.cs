using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Spaces.Functions.Helpers;

namespace SignalStore.Engine.Spaces.Computed.Helpers;

public static class BoundComputedFunctionBodyHelpers
{
    public static void RejectNamespaceVariablesOfAnotherType(this BoundComputedFunctionBody body, IReadOnlyList<VariablePath> namespaceVariablePaths, Func<VariablePath, VariableValueType> typeOf) =>
        FunctionBodyNamespaceVariableTypeRules.RejectNamespaceVariablesOfAnotherType(
            body.Binding.Function,
            [.. body.Binding.NamespaceVariables.Select(static variable => variable.Type)],
            namespaceVariablePaths,
            typeOf);
}
