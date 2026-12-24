using ScriptFoundry;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Scripting.Compilation.Effects.Helpers;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.SpaceFunctions;

namespace SignalStore.Engine.Scripting.Compilation.Effects;

public sealed record EffectScriptCompilationRequest(string Source, IReadOnlyList<VariablePath> InputPaths, IReadOnlyList<Type> InputTypes, IReadOnlyList<VariablePath> Writes, SpaceFunctionSignatures FunctionSignatures)
{
    public bool Equals(EffectScriptCompilationRequest? other) =>
        other is not null
        && Source == other.Source
        && InputPaths.SequenceEqual(other.InputPaths)
        && InputTypes.SequenceEqual(other.InputTypes)
        && Writes.SequenceEqual(other.Writes)
        && FunctionSignatures == other.FunctionSignatures;

    public override int GetHashCode() => HashCode.Combine(Source, InputPaths.Count, Writes.Count);

    internal ScriptContextSchemaConfiguration ToSchemaConfiguration() => new()
    {
        ContextBaseType = typeof(SpaceEffectScriptContext),
        Variables = [.. InputPaths.Select((path, slot) => new ScriptVariableDefinition(path.Text, InputTypes[slot], Writes.Contains(path)) { Slot = slot })],
        Functions = FunctionSignatures.ToScriptFunctionDefinitionsForEffects(),
        RootMembersAreContextMembers = true,
        NamesKeptOffTheContext = ScriptCompilerConfiguration.NamesReservedForTypesAndApis
    };

    internal ScriptDefinition ToScriptDefinition(string name, ScriptContextSchema schema) =>
        ScriptDefinition.Create(name, Source, typeof(Func<,>).MakeGenericType(schema.ContextType, typeof(ValueTask)), "context")
            .WithFirstParameterMembersInScope();

    internal int[] WriteIndexesBySchemaSlot() =>
        [.. InputPaths.Select(path => Writes.IndexOf(path))];
}
