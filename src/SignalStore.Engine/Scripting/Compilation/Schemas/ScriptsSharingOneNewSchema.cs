namespace SignalStore.Engine.Scripting.Compilation.Schemas;

public sealed record ScriptsSharingOneNewSchema(ComputedScriptInputsMergedIntoOneSchema Inputs, List<int> ScriptIndexes)
{
    public static ScriptsSharingOneNewSchema StartedBy(ComputedScriptCompilationRequest request, int scriptIndex)
    {
        var inputs = new ComputedScriptInputsMergedIntoOneSchema(request.FunctionSignatures);
        inputs.TryMergeTheInputsOf(request);
        return new ScriptsSharingOneNewSchema(inputs, [scriptIndex]);
    }

    public bool TryTake(ComputedScriptCompilationRequest request, int scriptIndex)
    {
        if (!Inputs.TryMergeTheInputsOf(request))
        {
            return false;
        }

        ScriptIndexes.Add(scriptIndex);
        return true;
    }
}
