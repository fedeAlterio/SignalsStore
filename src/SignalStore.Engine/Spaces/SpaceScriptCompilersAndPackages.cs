using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Actions;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.Packaging;

namespace SignalStore.Engine.Spaces;

public sealed record SpaceScriptCompilersAndPackages(
    ComputedScriptCompiler ComputedCompiler,
    ComputedScriptPackages ComputedPackages,
    EffectScriptCompiler EffectCompiler,
    EffectScriptPackages EffectPackages,
    ActionScriptCompiler ActionCompiler,
    ActionScriptPackages ActionPackages,
    FunctionCatalogScriptPackages FunctionCatalogPackages,
    ScriptPackageStoreToleratingFailures Packages);
