using SignalStore.Engine.Scripting.Compilation.Effects.Helpers;
using SignalStore.Engine.Contracts.Functions.Helpers;
using ScriptFoundry;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Helpers;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Context.FunctionBodies;
using SignalStore.Engine.Scripting.SpaceFunctions.Helpers;

using SignalStore.Engine.Scripting.Packaging.Dtos;
using SignalStore.Engine.Scripting.Packaging.Helpers;

namespace SignalStore.Engine.Scripting.SpaceFunctions;

public static class SpaceFunctionCatalogCompilation
{
    public static (CompiledSpaceFunctionCatalog Catalog, TTaken TakenBeforeDiscarding, PackagedSpaceFunction[] PackagedFunctions) CompileTogether<TTaken>(
        IReadOnlyList<SpaceFunctionDefinition> functions,
        Func<IReadOnlyList<ScriptContextSchema>, CompiledScriptBatch, TTaken> takeBeforeTheCompilationDataIsDiscarded)
    {
        var signatures = SignaturesOf(functions);
        IReadOnlyList<ScriptContextSchema> schemas = [];
        CompiledScriptBatch? batch = null;
        try
        {
            schemas = ScriptContextSchema.CreateMany([.. functions.Select(function => SchemaConfigurationOf(function, signatures))]);
            batch = ScriptCompilerConfiguration.Create(schemas).CompileBatch(functions.Select((function, index) => ScriptDefinitionOf(function, schemas[index])));
            var packagedFunctions = PackagedFunctionsOf(functions, batch, schemas);
            var catalog = CatalogOf(functions, new CompiledFunctionsWithTheirSchemas(batch, schemas), signatures, packagedFunctions, new InvokersOfACompiledBatch(batch, schemas));
            var taken = takeBeforeTheCompilationDataIsDiscarded(schemas, batch);
            batch.DiscardCompilationData();
            foreach (var schema in schemas)
            {
                schema.DiscardCompilationData();
            }

            return (catalog, taken, packagedFunctions);
        }
        catch (Exception failure)
        {
            batch?.Dispose();
            foreach (var schema in schemas)
            {
                schema.Dispose();
            }

            if (failure.IsAFailureOfTheScriptRatherThanOfTheMachine())
            {
                throw failure.ToScriptRejection();
            }

            throw;
        }
    }

    public static CompiledSpaceFunctionCatalog LoadFrom(LoadedScriptPackage loadedPackage, IReadOnlyList<SpaceFunctionDefinition> functions, IReadOnlyList<PackagedSpaceFunction> packagedFunctions) =>
        CatalogOf(functions, loadedPackage, SignaturesOf(functions), packagedFunctions, new InvokersOfALoadedPackage(loadedPackage));

    static SpaceFunctionSignatures SignaturesOf(IReadOnlyList<SpaceFunctionDefinition> functions) =>
        functions.Select(static function => function.Value).OfType<ScalarFunctionDefinition>().ToSignatures() with { BodiesInNameOrder = functions.ToBodySignatures() };

    static PackagedSpaceFunction[] PackagedFunctionsOf(IReadOnlyList<SpaceFunctionDefinition> functions, CompiledScriptBatch batch, IReadOnlyList<ScriptContextSchema> schemas)
    {
        var packagedFunctions = functions
            .Select((function, index) => PackagedFunctionOf(function, batch.Analyses[NameOf(function)], schemas[index]))
            .ToArray();
        DirectFactsByNameOf(packagedFunctions).RejectFunctionsThatCallThemselves();
        return packagedFunctions;
    }

    static CompiledSpaceFunctionCatalog CatalogOf(
        IReadOnlyList<SpaceFunctionDefinition> functions,
        IDisposable compiledCode,
        SpaceFunctionSignatures signatures,
        IReadOnlyList<PackagedSpaceFunction> packagedFunctions,
        ISpaceFunctionInvokers invokers)
    {
        var directFactsByName = DirectFactsByNameOf(packagedFunctions);
        var packagedFunctionsByName = packagedFunctions.ToDictionary(static function => function.Name, StringComparer.Ordinal);
        var scalarFunctionsByName = new Dictionary<string, CompiledScalarFunction>(StringComparer.Ordinal);
        var computedBodiesByName = new Dictionary<string, CompiledComputedBody>(StringComparer.Ordinal);
        var effectBodiesByName = new Dictionary<string, CompiledEffectBody>(StringComparer.Ordinal);
        for (var index = 0; index < functions.Count; index++)
        {
            var name = NameOf(functions[index]);
            switch (functions[index].Value)
            {
                case ScalarFunctionDefinition scalar:
                    scalarFunctionsByName[name] = new CompiledScalarFunction(
                        invokers.InvokerOf<Func<SpaceScriptContext, object?>>(index, name),
                        IdentityIndexes(scalar.Parameters.Count),
                        directFactsByName.FactsOf(name));
                    break;
                case ComputedBodyFunctionDefinition computedBody:
                    computedBodiesByName[name] = new CompiledComputedBody(
                        computedBody,
                        invokers.InvokerOf<Func<FunctionBodyScriptContext, object?>>(index, name),
                        IdentityIndexes(computedBody.Parameters.Count + computedBody.NamespaceVariables.Count),
                        directFactsByName.FactsOf(name));
                    break;
                case EffectBodyFunctionDefinition effectBody:
                    effectBodiesByName[name] = new CompiledEffectBody(
                        effectBody,
                        invokers.InvokerOf<Func<EffectFunctionBodyScriptContext, object?>>(index, name),
                        IdentityIndexes(effectBody.Parameters.Count + effectBody.NamespaceVariables.Count),
                        effectBody.WriteIndexesBySchemaSlot(),
                        ((PackagedEffectBodyFunction)packagedFunctionsByName[name]).ToEffectScriptFacts());
                    break;
            }
        }

        return new CompiledSpaceFunctionCatalog(compiledCode, signatures, scalarFunctionsByName, computedBodiesByName, effectBodiesByName);
    }

    static Dictionary<string, ComputedScriptFacts> DirectFactsByNameOf(IReadOnlyList<PackagedSpaceFunction> packagedFunctions) =>
        packagedFunctions.ToDictionary(static function => function.Name, static function => function.DirectFacts.ToFacts(), StringComparer.Ordinal);

    static ScriptContextSchemaConfiguration SchemaConfigurationOf(SpaceFunctionDefinition function, SpaceFunctionSignatures signatures) => function.Value switch
    {
        ScalarFunctionDefinition scalar => scalar.ToSchemaConfiguration(signatures),
        ComputedBodyFunctionDefinition computedBody => computedBody.ToSchemaConfiguration(signatures),
        EffectBodyFunctionDefinition effectBody => effectBody.ToSchemaConfiguration(signatures),
        _ => throw new ArgumentOutOfRangeException(nameof(function), function.Value, "A space function must hold one of its cases.")
    };

    static ScriptDefinition ScriptDefinitionOf(SpaceFunctionDefinition function, ScriptContextSchema schema) => function.Value switch
    {
        ScalarFunctionDefinition scalar => scalar.ToScriptDefinition(schema),
        ComputedBodyFunctionDefinition computedBody => computedBody.ToScriptDefinition(schema),
        EffectBodyFunctionDefinition effectBody => effectBody.ToScriptDefinition(schema),
        _ => throw new ArgumentOutOfRangeException(nameof(function), function.Value, "A space function must hold one of its cases.")
    };

    static PackagedSpaceFunction PackagedFunctionOf(SpaceFunctionDefinition function, ScriptAnalysis analysis, ScriptContextSchema schema)
    {
        if (function.Value is not EffectBodyFunctionDefinition)
        {
            return new PackagedFunctionWithComputedFacts(NameOf(function), analysis.FactsOfAComputedScript(schema).ToPackagedFacts());
        }

        var effectFacts = analysis.FactsOfAnEffect();
        return new PackagedEffectBodyFunction(NameOf(function), analysis.FactsOfAnEffectBody(schema).ToPackagedFacts(), effectFacts.IsAsync, effectFacts.CheckedPaths.ToPackagedPaths());
    }

    static string NameOf(SpaceFunctionDefinition function) => function.Name.Text;

    static int[] IdentityIndexes(int count) => [.. Enumerable.Range(0, count)];

    interface ISpaceFunctionInvokers
    {
        TInvoker InvokerOf<TInvoker>(int functionIndex, string name) where TInvoker : Delegate;
    }

    sealed class InvokersOfACompiledBatch(CompiledScriptBatch batch, IReadOnlyList<ScriptContextSchema> schemas) : ISpaceFunctionInvokers
    {
        public TInvoker InvokerOf<TInvoker>(int functionIndex, string name) where TInvoker : Delegate =>
            schemas[functionIndex].CreateHostInvoker<TInvoker>(batch.Functions[name]);
    }

    sealed class InvokersOfALoadedPackage(LoadedScriptPackage loadedPackage) : ISpaceFunctionInvokers
    {
        public TInvoker InvokerOf<TInvoker>(int functionIndex, string name) where TInvoker : Delegate =>
            loadedPackage.CreateHostInvoker<TInvoker>(name);
    }

    sealed class CompiledFunctionsWithTheirSchemas(CompiledScriptBatch batch, IReadOnlyList<ScriptContextSchema> schemas) : IDisposable
    {
        public void Dispose()
        {
            batch.Dispose();
            foreach (var schema in schemas)
            {
                schema.Dispose();
            }
        }
    }
}
