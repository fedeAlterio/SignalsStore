using ScriptFoundry;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Contracts.Actions.Helpers;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Scripting.Values.Helpers;

namespace SignalStore.Engine.Scripting.Compilation.Actions;

public sealed record ActionScriptCompilationRequest(ActionDefinition Action, IReadOnlyList<Type> VariableTypesOfTheReadsThenTheWrites, SpaceFunctionSignatures FunctionSignatures)
{
    public IReadOnlyList<VariablePath> VariablePathsOfTheReadsThenTheWrites { get; } = [.. Action.Reads, .. Action.Writes];

    public bool Equals(ActionScriptCompilationRequest? other) =>
        other is not null
        && Action == other.Action
        && VariableTypesOfTheReadsThenTheWrites.SequenceEqual(other.VariableTypesOfTheReadsThenTheWrites)
        && FunctionSignatures == other.FunctionSignatures;

    public override int GetHashCode() => HashCode.Combine(Action.Name, Action.Source);

    internal ScriptContextSchemaConfiguration ToSchemaConfigurationOfTheSource() => ToSchemaConfiguration(typeof(SpaceActionScriptContext), theWritesAreWritable: true);

    internal ScriptContextSchemaConfiguration ToSchemaConfigurationOfTheCondition() => ToSchemaConfiguration(typeof(SpaceScriptContext), theWritesAreWritable: false);

    internal int[] InputIndexesBySchemaSlot() =>
        [.. Enumerable.Range(0, Action.Parameters.Count + VariablePathsOfTheReadsThenTheWrites.Count)];

    internal int[] WriteIndexesBySchemaSlot() =>
        [.. Enumerable.Repeat(-1, Action.Parameters.Count), .. VariablePathsOfTheReadsThenTheWrites.Select(Action.Writes.IndexOf)];

    ScriptContextSchemaConfiguration ToSchemaConfiguration(Type contextBaseType, bool theWritesAreWritable) => new()
    {
        ContextBaseType = contextBaseType,
        Variables = [.. ParameterVariables(), .. VariablesOfTheReadsThenTheWrites(theWritesAreWritable)],
        Functions = FunctionSignatures.ToScriptFunctionDefinitions(),
        RootMembersAreContextMembers = true,
        NamesKeptOffTheContext = ScriptCompilerConfiguration.NamesReservedForTypesAndApis
    };

    IEnumerable<ScriptVariableDefinition> ParameterVariables() =>
        Action.Parameters.Select(static (parameter, slot) =>
            new ScriptVariableDefinition(parameter.Name.Text, parameter.Type.ToVariableValueType().ScriptValueType(), false) { Slot = slot });

    IEnumerable<ScriptVariableDefinition> VariablesOfTheReadsThenTheWrites(bool theWritesAreWritable) =>
        VariablePathsOfTheReadsThenTheWrites.Select((path, index) =>
            new ScriptVariableDefinition(path.Text, VariableTypesOfTheReadsThenTheWrites[index], theWritesAreWritable && index >= Action.Reads.Count) { Slot = Action.Parameters.Count + index });
}
