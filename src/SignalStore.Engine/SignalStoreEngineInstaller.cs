using Microsoft.Extensions.DependencyInjection;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Actions;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.Engine.Spaces.Partitions;
using SignalStore.Engine.Spaces.Routing;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.Engine.Spaces.Stopping;
using SignalStore.Engine.Spaces.VariableIndex.LivePages;
using SignalStore.Engine.Spaces.VariableIndex.Search;

namespace SignalStore.Engine;

public static class SignalStoreEngineInstaller
{
    public static IServiceCollection AddSignalStoreEngine(this IServiceCollection services) =>
        services
            .AddOptions()
            .AddSingleton<IActivationWorkingSetObserver, ObserverOfTheGrainsThatStartToStop>()
            .AddSingleton<ComputedScriptCompiler>()
            .AddSingleton<ScriptPackageStoreToleratingFailures>()
            .AddSingleton<ComputedScriptPackages>()
            .AddSingleton<EffectScriptCompiler>()
            .AddSingleton<ActionScriptCompiler>()
            .AddSingleton<ActionScriptPackages>()
            .AddSingleton<FunctionCatalogScriptPackages>()
            .AddSingleton<SpaceFunctionCatalogCompiler>()
            .AddSingleton<EffectScriptPackages>()
            .AddSingleton<SpaceScriptCompilersAndPackages>()
            .AddSingleton<SpacePartitionTopology>()
            .AddSignalStoreSpaces();

    public static IServiceCollection AddSignalStoreSpaces(this IServiceCollection services) =>
        services
            .AddSingleton<SpacePartitionDirectory>()
            .AddSingleton<ISignalStoreSpaces, SignalStoreSpaces>()
            .AddSingleton<ValueWritesCreatingTheMissingVariables>()
            .AddSingleton<VariableSearch>()
            .AddSingleton<VariableIndexChanges>()
            .AddSingleton<SharedVariablePathsPages>()
            .AddSingleton<LiveVariablesPages>()
            .AddSingleton<CachedSpaceIds>()
            .AddSingleton<SpaceCatalog>();
}
