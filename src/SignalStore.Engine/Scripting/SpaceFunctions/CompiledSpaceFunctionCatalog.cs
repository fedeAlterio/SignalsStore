using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Packaging.Dtos;
using SignalStore.Engine.Scripting.SpaceFunctions.Helpers;
using SignalStore.Engine.Scripting.Values.Helpers;

namespace SignalStore.Engine.Scripting.SpaceFunctions;

public sealed class CompiledSpaceFunctionCatalog : IDisposable
{
    readonly IDisposable _compiledCode;
    readonly IReadOnlyDictionary<string, CompiledScalarFunction> _functionsByName;
    readonly IReadOnlyDictionary<string, CompiledComputedBody> _computedBodiesByName;
    readonly IReadOnlyDictionary<string, CompiledEffectBody> _effectBodiesByName;
    int _isDisposed;

    internal CompiledSpaceFunctionCatalog(
        IDisposable compiledCode,
        SpaceFunctionSignatures signatures,
        IReadOnlyDictionary<string, CompiledScalarFunction> functionsByName,
        IReadOnlyDictionary<string, CompiledComputedBody> computedBodiesByName,
        IReadOnlyDictionary<string, CompiledEffectBody> effectBodiesByName)
    {
        _compiledCode = compiledCode;
        _functionsByName = functionsByName;
        _computedBodiesByName = computedBodiesByName;
        _effectBodiesByName = effectBodiesByName;
        Signatures = signatures;
    }

    public static CompiledSpaceFunctionCatalog Empty { get; } = new(
        new NothingCompiled(),
        SpaceFunctionSignatures.None,
        new Dictionary<string, CompiledScalarFunction>(),
        new Dictionary<string, CompiledComputedBody>(),
        new Dictionary<string, CompiledEffectBody>());

    public SpaceFunctionSignatures Signatures { get; }

    public PackageOfACatalog Package { get; private set; } = CatalogWithoutAPackage.Instance;

    public FunctionCatalogScriptPackage PackageSharedByEveryGrain => Package switch
    {
        FunctionCatalogScriptPackage package => package,
        CatalogWithoutAPackage => throw new InvalidOperationException("Only the catalog without functions has no package.")
    };

    public CompiledSpaceFunctionCatalog KeepingItsPackage(FunctionCatalogScriptPackage package)
    {
        Package = package;
        return this;
    }

    public object? Invoke(string name, object[] arguments, SpaceScriptContext caller)
    {
        if (_functionsByName.TryGetValue(name, out var function))
        {
            return function.Invoke(new SpaceScriptContext(arguments, function.ArgumentIndexesBySchemaSlot, caller.Time, this));
        }

        return BodyCalledFromAnEffect(name, arguments);
    }

    public PreparedComputedBodyCall PrepareTheComputedBodyCall(ComputedFunctionBodyBinding binding, ComputedResultShape resultShape, VariablePath boundVariable)
    {
        var body = _computedBodiesByName.TryGetValue(binding.Function.Text, out var compiled)
            ? compiled
            : throw new SignalStoreValidationException($"The function '{binding.Function}' no longer returns a computed body: set '{boundVariable}' again from a function.");
        body.Definition.RejectABindingItNoLongerMatches(binding, resultShape, boundVariable);
        var arguments = body.Definition.Parameters.CompleteTheArgumentsOf(binding.Function, binding.Arguments);
        return new PreparedComputedBodyCall(this, body, [.. arguments.Select(static argument => argument.ToScriptValue())]);
    }

    public PreparedEffectBodyCall PrepareTheEffectBodyCall(EffectFunctionBodyBinding binding, VariablePath boundVariable)
    {
        var body = _effectBodiesByName.TryGetValue(binding.Function.Text, out var compiled)
            ? compiled
            : throw new SignalStoreValidationException($"The function '{binding.Function}' no longer returns an effect body: set '{boundVariable}' again from a function.");
        body.Definition.RejectABindingItNoLongerMatches(binding, boundVariable);
        var arguments = body.Definition.Parameters.CompleteTheArgumentsOf(binding.Function, binding.Arguments);
        return new PreparedEffectBodyCall(this, body, [.. arguments.Select(static argument => argument.ToScriptValue())]);
    }

    public SpaceFunctionFacts FactsOfTheFunctionsCalled(IReadOnlyList<string> names)
    {
        var usesTime = false;
        var readsTheClockOrRandomness = false;
        var temporalSlotKeys = new List<string>();
        foreach (var name in names)
        {
            var facts = FunctionNamed(name).FactsIncludingTheFunctionsItCalls;
            usesTime |= facts.UsesTime;
            readsTheClockOrRandomness |= facts.ReadsTheClockOrRandomness;
            temporalSlotKeys.AddRange(facts.TemporalSlotKeys);
        }

        return new SpaceFunctionFacts(usesTime, readsTheClockOrRandomness, [.. temporalSlotKeys.Distinct(StringComparer.Ordinal)]);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) == 0)
        {
            _compiledCode.Dispose();
        }
    }

    object BodyCalledFromAnEffect(string name, object[] arguments)
    {
        if (_computedBodiesByName.TryGetValue(name, out var computedBody))
        {
            return computedBody.BodyCalledWith(arguments);
        }

        return _effectBodiesByName.TryGetValue(name, out var effectBody)
            ? effectBody.BodyCalledWith(arguments)
            : throw NoFunctionIsNamed(name);
    }

    CompiledScalarFunction FunctionNamed(string name) =>
        _functionsByName.TryGetValue(name, out var function)
            ? function
            : throw NoFunctionIsNamed(name);

    static SignalStoreValidationException NoFunctionIsNamed(string name) =>
        new($"No function is named '{name}': the script was compiled against functions that have changed since.");

    sealed class NothingCompiled : IDisposable
    {
        public void Dispose()
        {
        }
    }
}
