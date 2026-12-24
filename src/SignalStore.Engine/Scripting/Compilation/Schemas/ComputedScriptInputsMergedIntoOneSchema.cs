using SignalStore.Contracts.Paths;
using SignalStore.Engine.Scripting.SpaceFunctions;

namespace SignalStore.Engine.Scripting.Compilation.Schemas;

public sealed class ComputedScriptInputsMergedIntoOneSchema(SpaceFunctionSignatures functionSignatures)
{
    readonly Dictionary<VariablePath, ComputedScriptSchemaInput> _inputsByPath = new();

    public bool TryMergeTheInputsOf(ComputedScriptCompilationRequest request)
    {
        if (request.FunctionSignatures != functionSignatures || !HasRoomForAndAgreesOnEveryInputOf(request))
        {
            return false;
        }

        for (var index = 0; index < request.DependsOn.Count; index++)
        {
            _inputsByPath.TryAdd(request.DependsOn[index], new ComputedScriptSchemaInput(_inputsByPath.Count, request.InputTypes[index]));
        }

        return true;
    }

    public ComputedScriptSchemaInputs ToSchemaInputs() => new(new Dictionary<VariablePath, ComputedScriptSchemaInput>(_inputsByPath), functionSignatures);

    bool HasRoomForAndAgreesOnEveryInputOf(ComputedScriptCompilationRequest request)
    {
        var added = 0;
        for (var index = 0; index < request.DependsOn.Count; index++)
        {
            if (!_inputsByPath.TryGetValue(request.DependsOn[index], out var existing))
            {
                added++;
            }
            else if (existing.Type != request.InputTypes[index])
            {
                return false;
            }
        }

        return _inputsByPath.Count == 0 || _inputsByPath.Count + added <= ScriptLimits.MaximumInputsSharedByComputedScripts;
    }
}
