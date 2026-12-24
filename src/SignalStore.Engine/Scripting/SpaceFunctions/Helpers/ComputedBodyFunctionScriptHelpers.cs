using ScriptFoundry;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Context.FunctionBodies;
using SignalStore.Engine.Scripting.Values.Helpers;

namespace SignalStore.Engine.Scripting.SpaceFunctions.Helpers;

public static class ComputedBodyFunctionScriptHelpers
{
    public static ScriptContextSchemaConfiguration ToSchemaConfiguration(this ComputedBodyFunctionDefinition function, SpaceFunctionSignatures signatures) => new()
    {
        ContextBaseType = typeof(ComputedBodyScriptContext<>),
        Variables =
        [
            .. function.Parameters.InDeclarationOrder.Select(static (parameter, slot) => new ScriptVariableDefinition(parameter.Name.Text, parameter.Type.ScriptValueType()) { Slot = slot }),
            .. function.NamespaceVariables.Select((variable, index) => new ScriptVariableDefinition(variable.RelativePath.Text, variable.Type.ScriptValueType()) { Slot = function.Parameters.Count + index })
        ],
        Functions = signatures.ToScriptFunctionDefinitions(),
        RootMembersAreContextMembers = true,
        NamesKeptOffTheContext =
        [
            .. ScriptCompilerConfiguration.NamesReservedForTypesAndApis,
            .. function.NamespaceVariables.Select(static variable => variable.RelativePath.Segments[0]).Distinct(StringComparer.Ordinal)
        ]
    };

    public static ScriptDefinition ToScriptDefinition(this ComputedBodyFunctionDefinition function, ScriptContextSchema schema) =>
        ScriptDefinition.Create(function.Name.Text, function.Body, typeof(Func<,>).MakeGenericType(schema.ContextType, typeof(ComputedBody)), "context")
            .WithFirstParameterMembersInScope();
}
