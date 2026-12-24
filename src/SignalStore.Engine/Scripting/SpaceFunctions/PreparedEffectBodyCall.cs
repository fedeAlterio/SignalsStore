using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Context.Abstractions;
using SignalStore.Engine.Scripting.Context.FunctionBodies;

namespace SignalStore.Engine.Scripting.SpaceFunctions;

public sealed class PreparedEffectBodyCall(CompiledSpaceFunctionCatalog catalog, CompiledEffectBody body, object?[] scriptArguments)
{
    public CompiledSpaceFunctionCatalog Catalog => catalog;

    public bool IsAsync => body.IsAsync;

    public IReadOnlyList<VariablePath> CheckedPaths => body.Facts.CheckedPaths;

    public async ValueTask<StagedVariableWrites> Run(
        IReadOnlyList<object?> namespaceVariableValues,
        VariablePath namespacePath,
        IReadOnlyList<VariablePath> writes,
        ScriptTime time,
        IEffectRunInTheSpace runInTheSpace)
    {
        var stagedWrites = new StagedVariableWrites(writes);
        var context = new EffectFunctionBodyScriptContext(
            new ArgumentsFollowedByNamespaceVariableValues(scriptArguments, namespaceVariableValues),
            body.ValueIndexesBySchemaSlot,
            body.WriteIndexesBySchemaSlot,
            time,
            catalog,
            namespacePath,
            stagedWrites,
            new EffectPlatform(stagedWrites, runInTheSpace));
        var effectBody = body.Invoke(context) as EffectBodyRunningALambda
            ?? throw new SignalStoreValidationException($"The function '{body.Definition.Name}' did not return a body made with EffectBody.Create.");
        await effectBody.Run();
        return stagedWrites;
    }
}
