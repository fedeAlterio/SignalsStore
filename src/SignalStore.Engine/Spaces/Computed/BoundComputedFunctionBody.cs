using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Scripting.SpaceFunctions;

namespace SignalStore.Engine.Spaces.Computed;

public sealed class BoundComputedFunctionBody(ComputedFunctionBodyBinding binding, VariablePath boundVariable, ComputedResultShape resultShape, Action<IReadOnlyList<string>> whenANewCallIsPrepared)
{
    PreparedComputedBodyCall? _lastPreparedCall;

    public ComputedFunctionBodyBinding Binding => binding;

    public VariablePath NamespacePath { get; } = boundVariable.Parent;

    public PreparedComputedBodyCall CallPreparedFor(CompiledSpaceFunctionCatalog catalog)
    {
        if (_lastPreparedCall is { } prepared && ReferenceEquals(prepared.Catalog, catalog))
        {
            return prepared;
        }

        var call = catalog.PrepareTheComputedBodyCall(binding, resultShape, boundVariable);
        _lastPreparedCall = call;
        whenANewCallIsPrepared(call.Facts.TemporalSlotKeys);
        return call;
    }
}
