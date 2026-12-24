using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Helpers;

namespace SignalStore.Engine.Spaces.ScriptChanges;

public sealed class ScriptsPreparedAgainstAChange<TCompilation>(IReadOnlyList<ScriptPreparedAgainstAChange<TCompilation>> scripts) : IDisposable
    where TCompilation : class, IDisposable
{
    bool _wereAdopted;

    public void RejectAScriptTheChangeWouldStopCompiling()
    {
        foreach (var script in scripts)
        {
            if (script.Preparation.Value is ScriptThatDoesNotCompile rejected && script.CompiledBeforeTheChange())
            {
                throw new SignalStoreValidationException($"'{script.Name}' would no longer compile: {rejected.Error}");
            }
        }
    }

    public void AdoptEveryScript()
    {
        foreach (var script in scripts)
        {
            script.Adopt(script.Preparation);
        }

        _wereAdopted = true;
    }

    public void Dispose()
    {
        if (!_wereAdopted)
        {
            ScriptPreparationHelpers.ReleaseTheLeasesOf(scripts.Select(static script => script.Preparation));
        }
    }
}
