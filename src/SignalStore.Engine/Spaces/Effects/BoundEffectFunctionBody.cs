using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Spaces.Functions.Helpers;

namespace SignalStore.Engine.Spaces.Effects;

public sealed class BoundEffectFunctionBody(EffectFunctionBodyBinding binding, VariablePath boundVariable)
{
    PreparedEffectBodyCall? _lastPreparedCall;

    public EffectFunctionBodyBinding Binding => binding;

    public VariablePath NamespacePath { get; } = boundVariable.Parent;

    public IReadOnlyList<VariablePath> NamespaceVariablePaths { get; } = binding.NamespaceVariablePathsIn(boundVariable.Parent);

    public PreparedEffectBodyCall CallPreparedFor(CompiledSpaceFunctionCatalog catalog)
    {
        if (_lastPreparedCall is { } prepared && ReferenceEquals(prepared.Catalog, catalog))
        {
            return prepared;
        }

        _lastPreparedCall = catalog.PrepareTheEffectBodyCall(binding, boundVariable);
        return _lastPreparedCall;
    }

    public void RejectNamespaceVariablesOfAnotherType(Func<VariablePath, VariableValueType> typeOf) =>
        FunctionBodyNamespaceVariableTypeRules.RejectNamespaceVariablesOfAnotherType(
            binding.Function,
            [.. binding.NamespaceVariables.Select(static variable => variable.Type)],
            NamespaceVariablePaths,
            typeOf);
}
