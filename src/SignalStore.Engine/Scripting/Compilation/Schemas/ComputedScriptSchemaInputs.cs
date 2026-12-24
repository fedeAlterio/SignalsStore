using ScriptFoundry;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.SpaceFunctions;

namespace SignalStore.Engine.Scripting.Compilation.Schemas;

public sealed class ComputedScriptSchemaInputs(IReadOnlyDictionary<VariablePath, ComputedScriptSchemaInput> inputsByPath, SpaceFunctionSignatures functionSignatures)
{
    public bool Covers(ComputedScriptCompilationRequest request)
    {
        if (request.FunctionSignatures != functionSignatures)
        {
            return false;
        }

        for (var index = 0; index < request.DependsOn.Count; index++)
        {
            if (!inputsByPath.TryGetValue(request.DependsOn[index], out var input) || input.Type != request.InputTypes[index])
            {
                return false;
            }
        }

        return true;
    }

    public int[] InputIndexesBySchemaSlotOf(ComputedScriptCompilationRequest request)
    {
        var inputIndexesBySchemaSlot = new int[inputsByPath.Count];
        Array.Fill(inputIndexesBySchemaSlot, SpaceScriptContext.InputNotDeclaredByTheScript);
        for (var index = 0; index < request.DependsOn.Count; index++)
        {
            inputIndexesBySchemaSlot[inputsByPath[request.DependsOn[index]].Slot] = index;
        }

        return inputIndexesBySchemaSlot;
    }

    public ScriptContextSchemaConfiguration ToSchemaConfiguration() => new()
    {
        ContextBaseType = typeof(SpaceScriptContext),
        Variables = [.. inputsByPath.Select(input => new ScriptVariableDefinition(input.Key.Text, input.Value.Type) { Slot = input.Value.Slot })],
        Functions = functionSignatures.ToScriptFunctionDefinitions(),
        RootMembersAreContextMembers = true,
        NamesKeptOffTheContext = ScriptCompilerConfiguration.NamesReservedForTypesAndApis
    };
}
