using ScriptFoundry;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Tools;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Values.Helpers;

namespace SignalStore.Engine.Scripting.SpaceFunctions.Helpers;

public static class ScalarFunctionScriptHelpers
{
    public static SpaceFunctionSignatures ToSignatures(this IEnumerable<ScalarFunctionDefinition> functions) =>
        new(new ValueEqualList<SpaceFunctionSignature>(functions.OrderBy(static function => function.Name.Text, StringComparer.Ordinal).Select(ToSignature)), new ValueEqualList<SpaceFunctionSignature>([]));

    public static ScriptContextSchemaConfiguration ToSchemaConfiguration(this ScalarFunctionDefinition function, SpaceFunctionSignatures signatures) => new()
    {
        ContextBaseType = typeof(SpaceScriptContext),
        Variables = [.. function.Parameters.Select(static (parameter, slot) => new ScriptVariableDefinition(parameter.Name.Text, parameter.Type.ScriptValueType()) { Slot = slot })],
        Functions = signatures.ToScriptFunctionDefinitions(),
        RootMembersAreContextMembers = true,
        NamesKeptOffTheContext = ScriptCompilerConfiguration.NamesReservedForTypesAndApis
    };

    public static ScriptDefinition ToScriptDefinition(this ScalarFunctionDefinition function, ScriptContextSchema schema) =>
        ScriptDefinition.Create(function.Name.Text, function.Body, typeof(Func<,>).MakeGenericType(schema.ContextType, function.ReturnType.ScriptValueType()), "context")
            .WithFirstParameterMembersInScope();

    static SpaceFunctionSignature ToSignature(ScalarFunctionDefinition function) =>
        new(
            function.Name.Text,
            new ValueEqualList<ScriptParameter>(function.Parameters.Select(static parameter => new ScriptParameter(parameter.Name.Text, parameter.Type.ScriptValueType()))),
            function.ReturnType.ScriptValueType());
}
