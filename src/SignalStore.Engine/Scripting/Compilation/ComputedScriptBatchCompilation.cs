using ScriptFoundry;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Compilation.Helpers;
using SignalStore.Engine.Scripting.Compilation.Schemas;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Compilation;

public static class ComputedScriptBatchCompilation
{
    public static ComputedScriptCompilation[] CompileTogether(IReadOnlyList<ComputedScriptCompilationRequest> requests, ReusableComputedScriptSchemas reusableSchemas)
    {
        var schemas = ComputedScriptSchemasOfABatch.PlanFor(requests, reusableSchemas);
        CompiledScriptBatch? batch = null;
        try
        {
            batch = CompileBatch(requests, schemas);
            var compilations = CompilationsOfEveryScript(requests, batch, schemas);
            schemas.CompletedSuccessfully(reusableSchemas);
            batch.DiscardCompilationData();
            return compilations;
        }
        catch (Exception failure)
        {
            batch?.Dispose();
            schemas.Abandoned();
            if (failure.IsAFailureOfTheScriptRatherThanOfTheMachine())
            {
                throw failure.ToScriptRejection();
            }

            throw;
        }
    }

    public static ComputedScriptCompilation CompileWithItsOwnSchema(ComputedScriptCompilationRequest request)
    {
        using var schemasOfThisCompilationOnly = new ReusableComputedScriptSchemas(capacity: 0);
        return CompileTogether([request], schemasOfThisCompilationOnly)[0];
    }

    public static CompiledScriptBatch CompileBatch(IReadOnlyList<ComputedScriptCompilationRequest> requests, ComputedScriptSchemasOfABatch schemas) =>
        ScriptCompilerConfiguration.Create(schemas.DistinctSchemas).CompileBatch(requests.Select((request, index) => request.ToScriptDefinition(DeclarationName(index), schemas.SchemaOf(index).Schema)));

    public static ComputedScriptFacts FactsOfAScriptThatReadsOnlyItsDependencies(ComputedScriptCompilationRequest request, ScriptAnalysis analysis, ScriptContextSchema schema)
    {
        var facts = analysis.FactsOfAComputedScript(schema);
        if (facts.ReadVariablePaths.FirstOrDefault(path => !request.DependsOn.Contains(path)) is { Text: not null } undeclared)
        {
            throw new SignalStoreValidationException($"The script reads '{undeclared}', which is not among its dependencies.");
        }

        return facts;
    }

    public static string DeclarationName(int index) => "computed" + index;

    static ComputedScriptCompilation[] CompilationsOfEveryScript(IReadOnlyList<ComputedScriptCompilationRequest> requests, CompiledScriptBatch batch, ComputedScriptSchemasOfABatch schemas)
    {
        var analysesByDeclarationName = batch.Analyses;
        var functionsByDeclarationName = batch.Functions;
        var compiledCode = new ReferenceCountedDisposable(new CompiledBatchWithItsSchemas(batch, schemas.ReferencesHeldByTheBatch), requests.Count);
        return [.. requests.Select((request, index) => CompilationOfTheScriptAt(DeclarationName(index), request, analysesByDeclarationName, functionsByDeclarationName, schemas.SchemaOf(index), compiledCode))];
    }

    static ComputedScriptCompilation CompilationOfTheScriptAt(
        string declarationName,
        ComputedScriptCompilationRequest request,
        IReadOnlyDictionary<string, ScriptAnalysis> analysesByDeclarationName,
        IReadOnlyDictionary<string, Delegate> functionsByDeclarationName,
        SharedComputedScriptSchema schema,
        ReferenceCountedDisposable compiledCode)
    {
        var facts = FactsOfAScriptThatReadsOnlyItsDependencies(request, analysesByDeclarationName[declarationName], schema.Schema);
        var evaluate = schema.Schema.CreateHostInvoker<Func<SpaceScriptContext, object?, object?>>(functionsByDeclarationName[declarationName]);
        return new ComputedScriptCompilation(compiledCode, evaluate, schema.Inputs.InputIndexesBySchemaSlotOf(request), facts);
    }
}
