using ScriptFoundry;
using SignalStore.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Context.FunctionBodies;
using SignalStore.Engine.Scripting.Values.Helpers;

namespace SignalStore.Engine.Scripting.SpaceFunctions.Helpers;

public static class EffectBodyFunctionScriptHelpers
{
    public static ScriptContextSchemaConfiguration ToSchemaConfiguration(this EffectBodyFunctionDefinition function, SpaceFunctionSignatures signatures) => new()
    {
        ContextBaseType = typeof(EffectBodyScriptContext<>),
        Variables =
        [
            .. function.Parameters.InDeclarationOrder.Select(static (parameter, slot) => new ScriptVariableDefinition(parameter.Name.Text, parameter.Type.ScriptValueType()) { Slot = slot }),
            .. function.NamespaceVariables.Select((variable, index) => new ScriptVariableDefinition(variable.RelativePath.Text, variable.Type.ScriptValueType(), variable.IsWritten()) { Slot = function.Parameters.Count + index })
        ],
        Functions = signatures.ToScriptFunctionDefinitionsForEffects(),
        RootMembersAreContextMembers = true,
        NamesKeptOffTheContext =
        [
            .. ScriptCompilerConfiguration.NamesReservedForTypesAndApis,
            .. function.NamespaceVariables.Select(static variable => variable.RelativePath.Segments[0]).Distinct(StringComparer.Ordinal)
        ]
    };

    public static ScriptDefinition ToScriptDefinition(this EffectBodyFunctionDefinition function, ScriptContextSchema schema) =>
        ScriptDefinition.Create(function.Name.Text, function.Body, typeof(Func<,>).MakeGenericType(schema.ContextType, typeof(EffectBody)), "context")
            .WithFirstParameterMembersInScope();

    public static int[] WriteIndexesBySchemaSlot(this EffectBodyFunctionDefinition function)
    {
        var writeIndex = 0;
        return
        [
            .. Enumerable.Repeat(-1, function.Parameters.Count),
            .. function.NamespaceVariables.Select(variable => variable.IsWritten() ? writeIndex++ : -1)
        ];
    }

    static bool IsWritten(this EffectFunctionNamespaceVariable variable) =>
        variable.Role is EffectNamespaceVariableRole.Write or EffectNamespaceVariableRole.TriggerAndWrite;
}
