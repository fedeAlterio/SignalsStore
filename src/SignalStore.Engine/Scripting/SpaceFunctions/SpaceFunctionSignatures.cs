using ScriptFoundry;
using SignalStore.Engine.Contracts.Tools;

namespace SignalStore.Engine.Scripting.SpaceFunctions;

public sealed record SpaceFunctionSignatures(ValueEqualList<SpaceFunctionSignature> ScalarFunctionsInNameOrder, ValueEqualList<SpaceFunctionSignature> BodiesInNameOrder)
{
    public static SpaceFunctionSignatures None { get; } = new(new ValueEqualList<SpaceFunctionSignature>([]), new ValueEqualList<SpaceFunctionSignature>([]));

    public IReadOnlyList<ScriptContextFunctionDefinition> ToScriptFunctionDefinitions() =>
        [.. ScalarFunctionsInNameOrder.Select(static signature => signature.ToScriptFunctionDefinition())];

    public IReadOnlyList<ScriptContextFunctionDefinition> ToScriptFunctionDefinitionsForEffects() =>
        [.. ScalarFunctionsInNameOrder.Concat(BodiesInNameOrder).Select(static signature => signature.ToScriptFunctionDefinition())];

    public string PackageKeyPart() => string.Join(';', ScalarFunctionsInNameOrder);

    public string PackageKeyPartForEffects() => $"{PackageKeyPart()}|{string.Join(';', BodiesInNameOrder)}";
}
